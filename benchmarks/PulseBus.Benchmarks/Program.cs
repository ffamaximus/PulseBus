using System.Diagnostics;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Text;
using PulseBus.Benchmarks;

// PulseBus vs MassTransit on RabbitMQ. Usage: see benchmarks/README.md
//   dotnet run -c Release -f net11.0 --project benchmarks/PulseBus.Benchmarks -- --messages 50000 --runs 3

var settings = Args.Parse(args);
Console.WriteLine($"PulseBus vs MassTransit — RabbitMQ {settings.Host}:{settings.Port}");
Console.WriteLine($"{RuntimeInformation.FrameworkDescription}, {RuntimeInformation.OSDescription}, {Environment.ProcessorCount} CPUs, Server GC: {System.Runtime.GCSettings.IsServerGC}");
Console.WriteLine($"messages={settings.Messages} payload={settings.PayloadBytes}B publishConcurrency={settings.PublishConcurrency} " +
                  $"consumerConcurrency={settings.ConsumerConcurrency} prefetch={settings.Prefetch} runs={settings.Runs} (+1 warm-up)");
Console.WriteLine();

var payload = new string('x', settings.PayloadBytes);
var clients = new List<Func<IBenchClient>>();
if (settings.Library is "all" or "pulsebus") clients.Add(() => new PulseBusClient());
if (settings.Library is "all" or "masstransit") clients.Add(() => new MassTransitClient());

var throughput = new Dictionary<string, List<ThroughputResult>>();
var latency = new Dictionary<string, List<LatencyResult>>();

for (var run = 0; run <= settings.Runs; run++)
{
    var warmUp = run == 0;
    // Alternate the order every run so neither library always runs first.
    var order = run % 2 == 0 ? clients : Enumerable.Reverse(clients).ToList();

    foreach (var create in order)
    {
        if (settings.Scenario is "all" or "throughput")
        {
            var r = await Runner.ThroughputAsync(create(), settings, payload);
            Console.WriteLine($"{(warmUp ? "[warm-up] " : $"[run {run}] ")}{r}");
            if (!warmUp) Add(throughput, r.Library, r);
        }

        if (settings.Scenario is "all" or "latency")
        {
            var r = await Runner.LatencyAsync(create(), settings, payload);
            Console.WriteLine($"{(warmUp ? "[warm-up] " : $"[run {run}] ")}{r}");
            if (!warmUp) Add(latency, r.Library, r);
        }
    }
}

var report = Report.Build(settings, throughput, latency);
Console.WriteLine();
Console.WriteLine(report);

var resultsDir = Path.Combine(AppContext.BaseDirectory, "results");
Directory.CreateDirectory(resultsDir);
var file = Path.Combine(resultsDir, $"benchmark-{DateTime.Now:yyyyMMdd-HHmmss}.md");
await File.WriteAllTextAsync(file, report);
Console.WriteLine($"Saved: {file}");

static void Add<T>(Dictionary<string, List<T>> map, string key, T value)
{
    if (!map.TryGetValue(key, out var list)) map[key] = list = new List<T>();
    list.Add(value);
}

namespace PulseBus.Benchmarks
{
    public sealed record ThroughputResult(
        string Library, int Messages, TimeSpan PublishTime, TimeSpan EndToEndTime,
        long AllocatedBytes, int Gen0, int Gen1, int Gen2, bool Completed)
    {
        public double PublishRate => Messages / PublishTime.TotalSeconds;
        public double EndToEndRate => Messages / EndToEndTime.TotalSeconds;
        public double AllocatedKbPerMessage => AllocatedBytes / 1024.0 / Messages;

        public override string ToString() =>
            $"{Library,-12} throughput: publish {PublishRate,10:N0} msg/s | end-to-end {EndToEndRate,10:N0} msg/s | " +
            $"{AllocatedKbPerMessage:N2} KB/msg | GC {Gen0}/{Gen1}/{Gen2}{(Completed ? "" : " | TIMEOUT")}";
    }

    public sealed record LatencyResult(
        string Library, int Sent, int Received, double AchievedRate,
        double P50, double P95, double P99, double Max)
    {
        public override string ToString() =>
            $"{Library,-12} latency @ {AchievedRate:N0} msg/s: p50 {P50:N2} ms | p95 {P95:N2} ms | p99 {P99:N2} ms | max {Max:N2} ms" +
            (Received < Sent ? $" | LOST {Sent - Received}" : "");
    }

    public static class Runner
    {
        private const int WarmUpMessages = 500;

        public static async Task<ThroughputResult> ThroughputAsync(IBenchClient client, BenchSettings settings, string payload)
        {
            var names = RunNames.New();
            var collector = new Collector();
            try
            {
                await StartAndWarmUpAsync(client, settings, names, collector, payload);
                collector.Reset(settings.Messages);

                var (alloc0, g0, g1, g2) = Snapshot();
                var stopwatch = Stopwatch.StartNew();

                await Parallel.ForEachAsync(
                    Enumerable.Range(0, settings.Messages),
                    new ParallelOptions { MaxDegreeOfParallelism = settings.PublishConcurrency },
                    async (i, ct) => await client.PublishAsync(Create(payload), ct));

                var publishTime = stopwatch.Elapsed;
                var completed = await WaitAsync(collector, TimeSpan.FromSeconds(60 + settings.Messages / 1000));
                var endToEnd = stopwatch.Elapsed;
                var (alloc1, h0, h1, h2) = Snapshot();

                return new ThroughputResult(client.Name, settings.Messages, publishTime, endToEnd,
                    alloc1 - alloc0, h0 - g0, h1 - g1, h2 - g2, completed);
            }
            finally
            {
                await client.StopAsync();
                await BrokerCleanup.RunAsync(settings, names, client.Name);
            }
        }

        public static async Task<LatencyResult> LatencyAsync(IBenchClient client, BenchSettings settings, string payload)
        {
            var names = RunNames.New();
            var collector = new Collector();
            try
            {
                await StartAndWarmUpAsync(client, settings, names, collector, payload);

                var total = settings.LatencyRate * settings.LatencySeconds;
                collector.Reset(total);

                // Single publisher at a fixed rate: measures send -> receive time without queueing.
                var stopwatch = Stopwatch.StartNew();
                var sent = 0;
                while (sent < total)
                {
                    var due = Math.Min(total, (int)(stopwatch.Elapsed.TotalSeconds * settings.LatencyRate) + 1);
                    while (sent < due)
                    {
                        await client.PublishAsync(Create(payload), CancellationToken.None);
                        sent++;
                    }
                    await Task.Delay(1);
                }
                var achievedRate = sent / stopwatch.Elapsed.TotalSeconds;

                await WaitAsync(collector, TimeSpan.FromSeconds(30));
                var ms = collector.Latencies().Select(t => t * 1000.0 / Stopwatch.Frequency).OrderBy(x => x).ToArray();

                return new LatencyResult(client.Name, total, collector.Received, achievedRate,
                    Percentile(ms, 0.50), Percentile(ms, 0.95), Percentile(ms, 0.99), ms.Length == 0 ? 0 : ms[^1]);
            }
            finally
            {
                await client.StopAsync();
                await BrokerCleanup.RunAsync(settings, names, client.Name);
            }
        }

        // Starting includes declaring queues/bindings; a few messages confirm both sides are ready before measuring.
        private static async Task StartAndWarmUpAsync(IBenchClient client, BenchSettings settings, RunNames names,
            Collector collector, string payload)
        {
            await client.StartAsync(settings, names, collector);
            collector.Reset(WarmUpMessages);
            for (var i = 0; i < WarmUpMessages; i++)
                await client.PublishAsync(Create(payload), CancellationToken.None);
            if (!await WaitAsync(collector, TimeSpan.FromSeconds(30)))
                throw new InvalidOperationException($"{client.Name}: warm-up messages were not received. Is RabbitMQ running?");
        }

        private static BenchMessage Create(string payload) => new()
        {
            Id = Guid.NewGuid(),
            Payload = payload,
            SentAt = Stopwatch.GetTimestamp()
        };

        private static async Task<bool> WaitAsync(Collector collector, TimeSpan timeout)
        {
            try
            {
                await collector.WaitAsync(timeout);
                return true;
            }
            catch (TimeoutException)
            {
                return false;
            }
        }

        private static (long Allocated, int Gen0, int Gen1, int Gen2) Snapshot()
            => (GC.GetTotalAllocatedBytes(true), GC.CollectionCount(0), GC.CollectionCount(1), GC.CollectionCount(2));

        private static double Percentile(double[] sorted, double p)
            => sorted.Length == 0 ? 0 : sorted[Math.Min(sorted.Length - 1, (int)Math.Ceiling(p * sorted.Length) - 1)];
    }

    public static class Report
    {
        public static string Build(BenchSettings s,
            Dictionary<string, List<ThroughputResult>> throughput,
            Dictionary<string, List<LatencyResult>> latency)
        {
            var sb = new StringBuilder();
            var inv = CultureInfo.InvariantCulture;
            sb.AppendLine($"# PulseBus vs MassTransit — RabbitMQ ({DateTime.Now:yyyy-MM-dd HH:mm})");
            sb.AppendLine();
            sb.AppendLine($"- {RuntimeInformation.FrameworkDescription}, {RuntimeInformation.OSDescription}, {Environment.ProcessorCount} CPUs");
            sb.AppendLine($"- messages={s.Messages}, payload={s.PayloadBytes} B, publish concurrency={s.PublishConcurrency}, " +
                          $"consumer concurrency={s.ConsumerConcurrency}, prefetch={s.Prefetch}, runs={s.Runs} (median shown)");
            sb.AppendLine("- Both: same RabbitMQ.Client, publisher confirms, persistent messages, durable queues, System.Text.Json, publish through an exchange.");
            sb.AppendLine();

            if (throughput.Count > 0)
            {
                sb.AppendLine("## Throughput");
                sb.AppendLine();
                sb.AppendLine("| Library | Publish (msg/s) | End-to-end (msg/s) | Allocated (KB/msg) | GC gen0/1/2 |");
                sb.AppendLine("| :--- | ---: | ---: | ---: | :---: |");
                foreach (var (lib, runs) in throughput)
                {
                    var completed = runs.All(r => r.Completed) ? "" : " ⚠ timeout";
                    var publish = Median(runs.Select(r => r.PublishRate));
                    var endToEnd = Median(runs.Select(r => r.EndToEndRate));
                    var alloc = Median(runs.Select(r => r.AllocatedKbPerMessage));
                    var gen0 = Median(runs.Select(r => (double)r.Gen0));
                    var gen1 = Median(runs.Select(r => (double)r.Gen1));
                    var gen2 = Median(runs.Select(r => (double)r.Gen2));
                    sb.AppendLine(string.Create(inv, $"| {lib}{completed} | {publish:N0} | {endToEnd:N0} | {alloc:N2} | {gen0:N0}/{gen1:N0}/{gen2:N0} |"));
                }
                sb.AppendLine();
            }

            if (latency.Count > 0)
            {
                sb.AppendLine($"## Latency (target {s.LatencyRate} msg/s for {s.LatencySeconds} s, single publisher)");
                sb.AppendLine();
                sb.AppendLine("| Library | Achieved (msg/s) | p50 (ms) | p95 (ms) | p99 (ms) | max (ms) |");
                sb.AppendLine("| :--- | ---: | ---: | ---: | ---: | ---: |");
                foreach (var (lib, runs) in latency)
                {
                    var lost = runs.Any(r => r.Received < r.Sent) ? " ⚠ lost messages" : "";
                    var rate = Median(runs.Select(r => r.AchievedRate));
                    var p50 = Median(runs.Select(r => r.P50));
                    var p95 = Median(runs.Select(r => r.P95));
                    var p99 = Median(runs.Select(r => r.P99));
                    var max = Median(runs.Select(r => r.Max));
                    sb.AppendLine(string.Create(inv, $"| {lib}{lost} | {rate:N0} | {p50:N2} | {p95:N2} | {p99:N2} | {max:N2} |"));
                }
                sb.AppendLine();
            }

            return sb.ToString();
        }

        private static double Median(IEnumerable<double> values)
        {
            var v = values.OrderBy(x => x).ToArray();
            if (v.Length == 0) return 0;
            return v.Length % 2 == 1 ? v[v.Length / 2] : (v[v.Length / 2 - 1] + v[v.Length / 2]) / 2;
        }
    }

    public static class Args
    {
        public static BenchSettings Parse(string[] args)
        {
            var map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            for (var i = 0; i < args.Length - 1; i++)
                if (args[i].StartsWith("--", StringComparison.Ordinal))
                    map[args[i][2..]] = args[i + 1];

            string S(string key, string def) => map.TryGetValue(key, out var v) ? v : def;
            int N(string key, int def) => map.TryGetValue(key, out var v) ? int.Parse(v, CultureInfo.InvariantCulture) : def;

            return new BenchSettings(
                Host: S("host", "localhost"),
                Port: N("port", 5672),
                User: S("user", "bench"),
                Password: S("password", "bench"),
                Messages: N("messages", 50_000),
                PublishConcurrency: N("publish-concurrency", 16),
                ConsumerConcurrency: N("consumer-concurrency", 1),
                Prefetch: (ushort)N("prefetch", 100),
                PayloadBytes: N("payload", 256),
                Runs: N("runs", 3),
                LatencyRate: N("latency-rate", 1_000),
                LatencySeconds: N("latency-seconds", 10),
                Library: S("library", "all").ToLowerInvariant(),
                Scenario: S("scenario", "all").ToLowerInvariant());
        }
    }
}

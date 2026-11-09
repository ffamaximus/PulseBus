using System.Diagnostics;

namespace PulseBus.Benchmarks;

// Message used by both libraries (same type, same payload).
public sealed class BenchMessage
{
    public Guid Id { get; set; }

    // Stopwatch timestamp taken just before publishing (same process, so clocks match).
    public long SentAt { get; set; }

    public string Payload { get; set; } = "";
}

public sealed record BenchSettings(
    string Host,
    int Port,
    string User,
    string Password,
    int Messages,
    int PublishConcurrency,
    int ConsumerConcurrency,
    ushort Prefetch,
    int PayloadBytes,
    int Runs,
    int LatencyRate,
    int LatencySeconds,
    string Library,
    string Scenario);

// Unique names per run, so runs never share queues or bindings.
public sealed record RunNames(string RunId)
{
    public string PulseBusExchange => "bench.pulsebus";
    public string PulseBusQueue => $"bench.pulsebus.{RunId}";
    public string PulseBusRoutingKey => $"bench.{RunId}";
    public string MassTransitQueue => $"bench-masstransit-{RunId}";

    public static RunNames New() => new(Guid.NewGuid().ToString("N")[..8]);
}

// Common surface of the two libraries for the runner.
public interface IBenchClient
{
    string Name { get; }
    Task StartAsync(BenchSettings settings, RunNames names, Collector collector);
    Task PublishAsync(BenchMessage message, CancellationToken cancellationToken);
    Task StopAsync();
}

// Records what the consumer receives: count and send→receive latency.
public sealed class Collector
{
    private long[] _latencies = [];
    private int _received;
    private int _expected;
    private TaskCompletionSource _done = NewTcs();

    public int Received => Volatile.Read(ref _received);

    public void Reset(int expected)
    {
        _latencies = new long[expected];
        _expected = expected;
        _done = NewTcs();
        Volatile.Write(ref _received, 0);
    }

    public void Record(BenchMessage message)
    {
        var now = Stopwatch.GetTimestamp();
        var index = Interlocked.Increment(ref _received) - 1;
        if (index < _latencies.Length)
            _latencies[index] = now - message.SentAt;
        if (index + 1 == _expected)
            _done.TrySetResult();
    }

    public Task WaitAsync(TimeSpan timeout) => _done.Task.WaitAsync(timeout);

    public long[] Latencies() => _latencies.AsSpan(0, Math.Min(Received, _latencies.Length)).ToArray();

    private static TaskCompletionSource NewTcs() => new(TaskCreationOptions.RunContinuationsAsynchronously);
}

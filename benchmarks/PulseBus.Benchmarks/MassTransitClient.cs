using MassTransit;
using Microsoft.Extensions.DependencyInjection;

namespace PulseBus.Benchmarks;

public sealed class MassTransitBenchConsumer(Collector collector) : IConsumer<BenchMessage>
{
    public Task Consume(ConsumeContext<BenchMessage> context)
    {
        collector.Record(context.Message);
        return Task.CompletedTask;
    }
}

public sealed class MassTransitClient : IBenchClient
{
    private ServiceProvider? _services;
    private IBusControl? _bus;

    public string Name => "MassTransit";

    public async Task StartAsync(BenchSettings settings, RunNames names, Collector collector)
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton(collector);

        services.AddMassTransit(x =>
        {
            x.AddConsumer<MassTransitBenchConsumer>();
            x.UsingRabbitMq((context, cfg) =>
            {
                cfg.Host(settings.Host, (ushort)settings.Port, "/", h =>
                {
                    h.Username(settings.User);
                    h.Password(settings.Password);
                });

                cfg.ReceiveEndpoint(names.MassTransitQueue, e =>
                {
                    e.PrefetchCount = settings.Prefetch;
                    e.ConcurrentMessageLimit = settings.ConsumerConcurrency;
                    e.ConfigureConsumer<MassTransitBenchConsumer>(context);
                });
            });
        });

        _services = services.BuildServiceProvider();
        _bus = _services.GetRequiredService<IBusControl>();
        await _bus.StartAsync();
    }

    public Task PublishAsync(BenchMessage message, CancellationToken cancellationToken)
        => _bus!.Publish(message, cancellationToken);

    public async Task StopAsync()
    {
        if (_bus is not null)
            await _bus.StopAsync();
        if (_services is not null)
            await _services.DisposeAsync();
    }
}

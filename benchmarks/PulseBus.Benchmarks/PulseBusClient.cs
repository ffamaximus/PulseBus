using Microsoft.Extensions.DependencyInjection;
using PulseBus.Abstractions;
using PulseBus.Extensions;
using PulseBus.Listeners;
using PulseBus.RabbitMQ.Extensions;

namespace PulseBus.Benchmarks;

public sealed class PulseBusBenchListener(Collector collector) : IMessageHandler<BenchMessage>
{
    public Task HandleAsync(BenchMessage message, IMessageContext context)
    {
        collector.Record(message);
        return Task.CompletedTask;
    }
}

public sealed class PulseBusClient : IBenchClient
{
    private ServiceProvider? _services;
    private IMessageBus? _bus;
    private IMessageConsumer? _consumer;
    private string _routingKey = "";

    public string Name => "PulseBus";

    public async Task StartAsync(BenchSettings settings, RunNames names, Collector collector)
    {
        _routingKey = names.PulseBusRoutingKey;

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton(collector);
        services.AddScoped<PulseBusBenchListener>(); // like MassTransit's AddConsumer (scoped)

        services.AddPulseBus(bus => bus
            .UseRabbitMq(o =>
            {
                o.Host = settings.Host;
                o.Port = settings.Port;
                o.Username = settings.User;
                o.Password = settings.Password;
                o.Exchange = names.PulseBusExchange;            // publish through an exchange, like MassTransit
                o.PublisherConfirms = true;                      // MassTransit default
                o.MaxPublishChannels = Math.Max(1, settings.PublishConcurrency);
            })
            .ConfigureListener<PulseBusBenchListener>(l =>
            {
                l.Queue = names.PulseBusQueue;
                l.Topic = names.PulseBusRoutingKey;
                l.Prefetch = settings.Prefetch;
            }));

        _services = services.BuildServiceProvider();
        _bus = _services.GetRequiredService<IMessageBus>();
        _consumer = await ListenerHost.StartAsync<PulseBusBenchListener, BenchMessage>(_services);
    }

    public Task PublishAsync(BenchMessage message, CancellationToken cancellationToken)
        => _bus!.PublishAsync(_routingKey, message, cancellationToken);

    public async Task StopAsync()
    {
        if (_consumer is not null)
        {
            await _consumer.StopAsync();
            if (_consumer is IAsyncDisposable disposable)
                await disposable.DisposeAsync();
        }

        if (_services is not null)
            await _services.DisposeAsync();
    }
}

#nullable enable
using System;
using System.Collections.Generic;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using PulseBus.Abstractions;
using PulseBus.Models;

namespace PulseBus.Listeners;

/// <summary>
/// Starts the listeners registered with AddListeners()/AddListener() when the host starts and stops them on
/// shutdown, whatever the provider. A discovered listener starts when it has [Queue] or an entry in
/// PulseBus:Listeners; an entry with "Enabled": false keeps it stopped.
/// </summary>
internal sealed class PulseBusListenersHostedService : IHostedService
{
    private static readonly MethodInfo StartMethod =
        typeof(ListenerHost).GetMethod(nameof(ListenerHost.StartAsync))!;

    private readonly IServiceProvider _services;
    private readonly ListenerRegistry _registry;
    private readonly ILogger _logger;
    private readonly List<IMessageConsumer> _consumers = new();

    public PulseBusListenersHostedService(IServiceProvider services, ListenerRegistry registry)
    {
        _services = services;
        _registry = registry;
        _logger = services.GetService<ILoggerFactory>()?.CreateLogger<PulseBusListenersHostedService>()
                  ?? (ILogger)NullLogger.Instance;
    }

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        var options = _services.GetRequiredService<BusOptions>();

        foreach (var registration in _registry.Registrations)
        {
            options.Listeners.TryGetValue(registration.ListenerType.Name, out var config);

            if (config is { Enabled: false })
            {
                _logger.LogInformation("PulseBus listener {Listener} is disabled by configuration", registration.ListenerType.Name);
                continue;
            }

            if (!registration.Explicit && !registration.HasQueueAttribute && config is null)
                continue; // IMessageHandler<T> without [Queue] or configuration: not a bus listener.

            var start = StartMethod.MakeGenericMethod(registration.ListenerType, registration.MessageType);
            var consumer = await (Task<IMessageConsumer>)start.Invoke(null, new object[] { _services, cancellationToken })!;
            _consumers.Add(consumer);
        }
    }

    public async Task StopAsync(CancellationToken cancellationToken)
    {
        foreach (var consumer in _consumers)
        {
            try
            {
                await consumer.StopAsync(cancellationToken);
                if (consumer is IAsyncDisposable disposable)
                    await disposable.DisposeAsync();
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "PulseBus could not stop a listener consumer");
            }
        }

        _consumers.Clear();
    }
}

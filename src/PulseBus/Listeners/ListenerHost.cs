#nullable enable
using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using PulseBus.Abstractions;
using PulseBus.Exceptions;
using PulseBus.Models;
using PulseBus.Pipeline;

namespace PulseBus.Listeners;

/// <summary>
/// Starts listeners the same way for every provider: resolves the settings (configuration &gt; attributes
/// &gt; convention), validates the handler, builds the pipeline once and asks the provider for a consumer.
/// </summary>
public static class ListenerHost
{
    /// <summary>Resolves the settings, validates the handler, builds the pipeline and starts the consumer.</summary>
    /// <typeparam name="TListener">Listener class.</typeparam>
    /// <typeparam name="TMessage">Message type.</typeparam>
    /// <param name="services">Root service provider.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The started consumer.</returns>
    public static async Task<IMessageConsumer> StartAsync<TListener, TMessage>(
        IServiceProvider services,
        CancellationToken cancellationToken = default)
        where TListener : class
    {
        var options = services.GetRequiredService<BusOptions>();
        var logger = services.GetService<ILoggerFactory>()?.CreateLogger(typeof(ListenerHost).FullName!);

        options.Listeners.TryGetValue(typeof(TListener).Name, out var config);
        var settings = ListenerSettings.Resolve(typeof(TListener), typeof(TMessage), config);

        // Fails fast (at startup) if the listener has no valid handler.
        var invoke = ListenerInvoker.Create<TListener, TMessage>();

        // A listener with its own retry replaces the global retry middleware (never both).
        var hasListenerRetry = settings.RetryAttempts is not null;
        var middlewares = options.Middlewares
            .Where(m => !(hasListenerRetry && m is IRetryMiddleware))
            .ToList();
        if (settings.RetryAttempts is > 1)
            middlewares.Add(new ListenerRetryMiddleware(settings.RetryAttempts.Value, settings.RetryDelaySeconds));

        // Built once and reused for every message.
        var pipeline = MiddlewarePipeline.Build(
            async ctx =>
            {
                var message = options.Serializer.Deserialize<TMessage>(ctx.Envelope.Payload);
                var listener = ctx.Services.GetService<TListener>()
                               ?? ActivatorUtilities.CreateInstance<TListener>(ctx.Services);
                await invoke(listener, message, ctx.MessageContext);
            },
            middlewares);

        Func<MessageEnvelope, IMessageContext, Task> handler = (envelope, messageContext) =>
            MessageDispatcher.DispatchAsync(services, pipeline, envelope, messageContext);

        var provider = services.GetService<IBusProvider>()
            ?? options.Provider
            ?? throw new PulseBusException(
                "IBusProvider not registered. Call UseRabbitMq (or another provider) during configuration.");

        IMessageConsumer consumer;
        if (provider is IListenerConsumerFactory factory)
        {
            consumer = factory.CreateListenerConsumer(settings, handler);
        }
        else
        {
            if (settings.Topic is not null || settings.DeadLetter is not null)
                throw new PulseBusException(
                    $"Listener {settings.ListenerType.Name} uses Topic/DeadLetter, but provider {provider.GetType().Name} " +
                    "does not support listener settings. Remove them or use a provider that supports them.");

            if (settings.Prefetch is not null)
                logger?.LogWarning("Provider {Provider} ignores Prefetch for listener {Listener}",
                    provider.GetType().Name, settings.ListenerType.Name);

            consumer = provider.CreateConsumer(settings.Queue, handler);
        }

        await consumer.StartAsync(cancellationToken);

        logger?.LogInformation("PulseBus listener {Listener} subscribed to queue {Queue}",
            settings.ListenerType.Name, settings.Queue);

        return consumer;
    }
}

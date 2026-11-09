#nullable enable
using System;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using PulseBus.Diagnostics;
using PulseBus.Exceptions;
using PulseBus.Models;
using PulseBus.Pipeline;

namespace PulseBus.Abstractions;

/// <summary>
/// Default <see cref="IMessageBus"/>: serializes messages, runs the middleware pipeline and delegates the
/// transport to the configured <see cref="IBusProvider"/>. Registered by <c>AddPulseBus</c>.
/// </summary>
public class DefaultMessageBus : IMessageBus
{
    private readonly BusOptions _options;
    private readonly IServiceProvider? _serviceProvider;

    /// <summary>Creates the bus without a service provider (no DI scope per message).</summary>
    /// <param name="options">Bus options.</param>
    [Obsolete("Use the constructor that accepts IServiceProvider.")]
    public DefaultMessageBus(BusOptions options) : this(options, null)
    {
    }

    /// <summary>Creates the bus.</summary>
    /// <param name="options">Bus options.</param>
    /// <param name="serviceProvider">Root service provider used to resolve the provider and to create one DI scope per message.</param>
    public DefaultMessageBus(BusOptions options, IServiceProvider? serviceProvider)
    {
        _options = options;
        _serviceProvider = serviceProvider;
    }

    // A provider registered in DI wins; a provider assigned to BusOptions.Provider keeps working as before.
    private IBusProvider Provider => _serviceProvider?.GetService<IBusProvider>()
        ?? _options.Provider
        ?? throw new PulseBusException(
            "IBusProvider not registered. Call UseRabbitMq (or another provider) during configuration.");

    /// <inheritdoc />
    public Task PublishAsync<T>(string topic, T message, CancellationToken cancellationToken = default)
        => PublishAsync(topic, message, new PublishOptions(), cancellationToken);

    /// <inheritdoc />
    public Task PublishAsync<T>(string topic, T message, PublishOptions options, CancellationToken cancellationToken = default)
        => ProduceAsync(topic, _options.Serializer.Serialize(message), options, cancellationToken);

    /// <inheritdoc />
    public Task SendAsync(object command, CancellationToken ct = default)
        => ProduceAsync(command.GetType().Name, _options.Serializer.Serialize<object>(command), new PublishOptions(), ct);

    private async Task ProduceAsync(string topic, byte[] payload, PublishOptions? publishOptions, CancellationToken cancellationToken)
    {
        using var activity = PulseBusDiagnostics.StartPublishActivity(topic);

        var headers = new MessageHeaders();
        if (publishOptions?.Headers is { } extra)
            foreach (var (key, value) in extra)
                headers[key] = value;

        PulseBusDiagnostics.InjectTraceContext(headers);

        var envelope = new MessageEnvelope
        {
            MessageId = NotEmpty(publishOptions?.MessageId) ?? Guid.NewGuid().ToString(),
            CorrelationId = NotEmpty(publishOptions?.CorrelationId)
                            ?? NotEmpty(PulseBusContext.Current?.CorrelationId)
                            ?? (Activity.Current is { IdFormat: ActivityIdFormat.W3C } current
                                ? current.TraceId.ToString()
                                : null)
                            ?? Guid.NewGuid().ToString(),
            Topic = topic,
            Payload = payload,
            Headers = headers
        };

        await Provider.CreateProducer().ProduceAsync(envelope, cancellationToken);
    }

    private static string? NotEmpty(string? value) => string.IsNullOrEmpty(value) ? null : value;

    /// <inheritdoc />
    public Task SubscribeAsync<T>(string topic, Func<T, IMessageContext, Task> handler)
        => SubscribeAsync(topic, handler, CancellationToken.None);

    /// <inheritdoc />
    public Task SubscribeAsync<T>(string topic, Func<T, IMessageContext, Task> handler, CancellationToken cancellationToken)
    {
        // Built once per subscription, reused for every message.
        var pipeline = MiddlewarePipeline.Build(
            async ctx =>
            {
                var message = _options.Serializer.Deserialize<T>(ctx.Envelope.Payload);
                await handler(message, ctx.MessageContext);
            },
            _options.Middlewares);

        var consumer = Provider.CreateConsumer(topic, (envelope, messageContext) =>
            MessageDispatcher.DispatchAsync(_serviceProvider, pipeline, envelope, messageContext));

        return consumer.StartAsync(cancellationToken);
    }
}

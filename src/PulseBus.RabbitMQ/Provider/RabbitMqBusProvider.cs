#nullable enable
using System;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using PulseBus.Abstractions;
using PulseBus.Attributes;
using PulseBus.Exceptions;
using PulseBus.Listeners;
using PulseBus.Models;
using PulseBus.RabbitMQ.Connection;
using PulseBus.RabbitMQ.Consumer;
using PulseBus.RabbitMQ.Producer;

namespace PulseBus.RabbitMQ.Provider;

/// <summary>RabbitMQ implementation of <see cref="IBusProvider"/> and <see cref="IListenerConsumerFactory"/>.</summary>
public class RabbitMqBusProvider : IBusProvider, IListenerConsumerFactory, IAsyncDisposable
{
    private readonly RabbitMqConnection _connection;
    private readonly RabbitMqProducer _producer;
    private readonly ILoggerFactory? _loggerFactory;

    /// <summary>Creates the provider.</summary>
    /// <param name="connection">Shared RabbitMQ connection.</param>
    /// <param name="loggerFactory">Logger factory, or <c>null</c>.</param>
    public RabbitMqBusProvider(RabbitMqConnection connection, ILoggerFactory? loggerFactory = null)
    {
        _connection = connection;
        _loggerFactory = loggerFactory;
        _producer = new RabbitMqProducer(connection, loggerFactory?.CreateLogger<RabbitMqProducer>());
    }

    /// <summary>Creates the provider. Obsolete: the serializer is not used.</summary>
    /// <param name="connection">Shared RabbitMQ connection.</param>
    /// <param name="serializer">Not used.</param>
    [Obsolete("The serializer is not used by the provider. Use RabbitMqBusProvider(RabbitMqConnection).")]
    public RabbitMqBusProvider(RabbitMqConnection connection, IMessageSerializer serializer) : this(connection)
    {
    }

    /// <summary>Creates the provider. Obsolete: the options are not used.</summary>
    /// <param name="connection">Shared RabbitMQ connection.</param>
    /// <param name="options">Not used.</param>
    [Obsolete("Use RabbitMqBusProvider(RabbitMqConnection).")]
    public RabbitMqBusProvider(RabbitMqConnection connection, BusOptions options) : this(connection)
    {
    }

    /// <summary>Returns the shared, thread-safe producer (no channel is opened per call).</summary>
    public IMessageProducer CreateProducer() => _producer;

    /// <inheritdoc />
    public IMessageConsumer CreateConsumer(string topic, Func<MessageEnvelope, IMessageContext, Task> handler)
        => new RabbitMqConsumer(_connection, topic, handler,
            logger: _loggerFactory?.CreateLogger<RabbitMqConsumer>());

    /// <summary>
    /// RabbitMQ honours every listener setting: Prefetch → basic.qos, DeadLetter → dead-letter queue (DLX),
    /// Topic → queue binding on <see cref="RabbitMqConnectionOptions.Exchange"/>.
    /// </summary>
    public IMessageConsumer CreateListenerConsumer(
        ListenerSettings settings,
        Func<MessageEnvelope, IMessageContext, Task> handler)
    {
        if (!string.IsNullOrWhiteSpace(settings.Topic) && !_connection.Options.UsesExchange)
            throw new PulseBusException(
                $"Listener {settings.ListenerType.Name} subscribes to topic '{settings.Topic}', which needs an exchange. " +
                "Set PulseBus:RabbitMq:Exchange (or options.Exchange in UseRabbitMq), or remove the Topic.");

        return new RabbitMqConsumer(
            connection: _connection,
            topic: settings.Queue,
            handler: handler,
            prefetchAttr: settings.Prefetch is { } prefetch ? new PrefetchAttribute(prefetch) : null,
            deadLetterAttr: settings.DeadLetter is { } deadLetter ? new DeadLetterAttribute(deadLetter) : null,
            logger: _loggerFactory?.CreateLogger<RabbitMqConsumer>(),
            bindingKey: settings.Topic);
    }

    /// <summary>Closes the shared producer.</summary>
    public ValueTask DisposeAsync() => _producer.DisposeAsync();
}

#nullable enable
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using PulseBus.Abstractions;
using PulseBus.Attributes;
using PulseBus.Models;
using PulseBus.RabbitMQ.Connection;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace PulseBus.RabbitMQ.Consumer;

/// <summary>Consumes a RabbitMQ queue: declares it (with dead letter and binding when configured), applies prefetch and acks/rejects every message.</summary>
public class RabbitMqConsumer : IMessageConsumer, IAsyncDisposable
{
    private readonly RabbitMqConnection _connection;
    private readonly string _topic;
    private readonly Func<MessageEnvelope, IMessageContext, Task> _handler;
    private readonly PrefetchAttribute? _prefetchAttr;
    private readonly DeadLetterAttribute? _deadLetterAttr;
    private readonly ILogger _logger;
    private readonly string _bindingKey;
    private IChannel? _channel;

    /// <summary>Creates the consumer (not started).</summary>
    /// <param name="connection">Shared RabbitMQ connection.</param>
    /// <param name="topic">Queue name.</param>
    /// <param name="handler">Called for every received message.</param>
    /// <param name="prefetchAttr">Prefetch, or <c>null</c>.</param>
    /// <param name="deadLetterAttr">Dead-letter queue, or <c>null</c>.</param>
    /// <param name="logger">Logger, or <c>null</c>.</param>
    /// <param name="bindingKey">Routing key bound to the exchange (publish/subscribe); default: the queue name.</param>
    public RabbitMqConsumer(
        RabbitMqConnection connection,
        string topic,
        Func<MessageEnvelope, IMessageContext, Task> handler,
        PrefetchAttribute? prefetchAttr = null,
        DeadLetterAttribute? deadLetterAttr = null,
        ILogger? logger = null,
        string? bindingKey = null)
    {
        _connection = connection;
        _topic = topic;
        _handler = handler;
        _prefetchAttr = prefetchAttr;
        _deadLetterAttr = deadLetterAttr;
        _logger = logger ?? NullLogger.Instance;
        _bindingKey = string.IsNullOrWhiteSpace(bindingKey) ? topic : bindingKey!;
    }

    /// <summary>Creates the consumer (not started). Obsolete: BusOptions is not used.</summary>
    /// <param name="connection">Shared RabbitMQ connection.</param>
    /// <param name="topic">Queue name.</param>
    /// <param name="handler">Called for every received message.</param>
    /// <param name="options">Not used.</param>
    /// <param name="prefetchAttr">Prefetch, or <c>null</c>.</param>
    /// <param name="deadLetterAttr">Dead-letter queue, or <c>null</c>.</param>
    [Obsolete("BusOptions is no longer used by the consumer; middlewares run in the bus pipeline.")]
    public RabbitMqConsumer(
        RabbitMqConnection connection,
        string topic,
        Func<MessageEnvelope, IMessageContext, Task> handler,
        BusOptions options,
        PrefetchAttribute? prefetchAttr = null,
        DeadLetterAttribute? deadLetterAttr = null)
        : this(connection, topic, handler, prefetchAttr, deadLetterAttr)
    {
    }

    /// <summary>Queue name.</summary>
    public string Queue => _topic;

    /// <inheritdoc />
    public async Task StartAsync(CancellationToken cancellationToken = default)
    {
        var conn = await _connection.GetConnectionAsync();
        _channel = await conn.CreateChannelAsync(cancellationToken: cancellationToken);

        var args = new Dictionary<string, object?>();

        if (_deadLetterAttr != null)
        {
            args["x-dead-letter-exchange"] = "";
            args["x-dead-letter-routing-key"] = _deadLetterAttr.QueueName;
            await _channel.QueueDeclareAsync(
                queue: _deadLetterAttr.QueueName,
                durable: true,
                exclusive: false,
                autoDelete: false,
                arguments: null,
                cancellationToken: cancellationToken);
        }

        await _channel.QueueDeclareAsync(
            queue: _topic,
            durable: true,
            exclusive: false,
            autoDelete: false,
            arguments: args,
            cancellationToken: cancellationToken);

        // Publish/subscribe (optional): every listener queue gets its own copy of the events it binds to.
        var rmqOptions = _connection.Options;
        if (rmqOptions.UsesExchange)
        {
            await _channel.ExchangeDeclareAsync(
                exchange: rmqOptions.Exchange!,
                type: rmqOptions.ExchangeType,
                durable: true,
                autoDelete: false,
                cancellationToken: cancellationToken);

            await _channel.QueueBindAsync(
                queue: _topic,
                exchange: rmqOptions.Exchange!,
                routingKey: _bindingKey,
                cancellationToken: cancellationToken);
        }

        if (_prefetchAttr != null)
        {
            await _channel.BasicQosAsync(
                prefetchSize: 0,
                prefetchCount: _prefetchAttr.Count,
                global: false,
                cancellationToken: cancellationToken);
        }

        var consumer = new AsyncEventingBasicConsumer(_channel);
        consumer.ReceivedAsync += OnMessageReceived;

        await _channel.BasicConsumeAsync(
            queue: _topic,
            autoAck: false,
            consumer: consumer,
            cancellationToken: cancellationToken);

        if (rmqOptions.UsesExchange)
            _logger.LogInformation("PulseBus consumer started on queue {Queue} (bound to '{Exchange}' with '{BindingKey}')",
                _topic, rmqOptions.Exchange, _bindingKey);
        else
            _logger.LogInformation("PulseBus consumer started on queue {Queue}", _topic);
    }

    private async Task OnMessageReceived(object sender, BasicDeliverEventArgs args)
    {
        var context = new RabbitMqMessageContext(_channel!, args);

        try
        {
            var envelope = new MessageEnvelope
            {
                MessageId = args.BasicProperties.MessageId,
                CorrelationId = args.BasicProperties.CorrelationId,
                Topic = _topic,
                Payload = args.Body.ToArray(),
                Headers = context.Headers
            };

            await _handler(envelope, context);

            // The handler may have settled the message itself (ctx.AcknowledgeAsync / RejectAsync).
            await context.AcknowledgeAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex,
                "PulseBus failed to process message {MessageId} from queue {Queue}; it is rejected without requeue{DeadLetter}",
                args.BasicProperties.MessageId, _topic,
                _deadLetterAttr is null ? " and discarded (no [DeadLetter] configured)" : $" and sent to '{_deadLetterAttr.QueueName}'");

            try
            {
                await context.RejectAsync(requeue: false);
            }
            catch (Exception nackEx)
            {
                _logger.LogError(nackEx, "PulseBus could not reject message {MessageId}", args.BasicProperties.MessageId);
            }
        }
    }

    /// <inheritdoc />
    public async Task StopAsync(CancellationToken cancellationToken = default)
    {
        if (_channel is { IsOpen: true })
            await _channel.CloseAsync(cancellationToken);
    }

    /// <summary>Closes the channel.</summary>
    public async ValueTask DisposeAsync()
    {
        if (_channel is not null)
        {
            await _channel.DisposeAsync();
            _channel = null;
        }
    }
}

#nullable enable
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using PulseBus.Abstractions;
using PulseBus.Exceptions;
using PulseBus.Models;
using PulseBus.RabbitMQ.Connection;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using RabbitMQ.Client.Exceptions;

namespace PulseBus.RabbitMQ.Producer;

/// <summary>
/// Thread-safe producer backed by a bounded pool of channels. One instance is shared by the
/// whole application (see <see cref="Provider.RabbitMqBusProvider"/>): channels are reused across
/// publishes instead of being opened and closed per message.
/// </summary>
public class RabbitMqProducer : IMessageProducer, IAsyncDisposable
{
    private const string ProviderName = "RabbitMQ";

    private readonly RabbitMqConnection _connection;
    private readonly RabbitMqConnectionOptions _options;
    private readonly ILogger _logger;
    private readonly ConcurrentBag<IChannel> _idleChannels = new();
    private readonly SemaphoreSlim _slots;
    private bool _disposed;

    /// <summary>Creates the producer.</summary>
    /// <param name="connection">Shared RabbitMQ connection.</param>
    /// <param name="logger">Logger, or <c>null</c>.</param>
    public RabbitMqProducer(RabbitMqConnection connection, ILogger? logger = null)
    {
        _connection = connection;
        _options = connection.Options;
        _logger = logger ?? NullLogger.Instance;
        _slots = new SemaphoreSlim(Math.Max(1, _options.MaxPublishChannels));
    }

    /// <summary>Creates the producer. Obsolete: the serializer is not used.</summary>
    /// <param name="connection">Shared RabbitMQ connection.</param>
    /// <param name="serializer">Not used.</param>
    [Obsolete("The serializer is not used by the producer. Use RabbitMqProducer(RabbitMqConnection).")]
    public RabbitMqProducer(RabbitMqConnection connection, IMessageSerializer serializer) : this(connection)
    {
    }

    /// <inheritdoc />
    public async Task ProduceAsync(MessageEnvelope envelope, CancellationToken cancellationToken = default)
    {
        if (_disposed) throw new ObjectDisposedException(nameof(RabbitMqProducer));

        var exchange = _options.UsesExchange ? _options.Exchange! : "";

        await _slots.WaitAsync(cancellationToken);
        IChannel? channel = null;
        try
        {
            channel = await RentChannelAsync(cancellationToken);

            var props = new BasicProperties
            {
                MessageId = envelope.MessageId,
                CorrelationId = envelope.CorrelationId,
                Headers = new Dictionary<string, object?>(envelope.Headers),
                DeliveryMode = DeliveryModes.Persistent
            };

            // With publisher confirms this completes when the broker confirms the message and throws
            // if it was nacked or returned as unroutable (mandatory = true).
            await channel.BasicPublishAsync(
                exchange: exchange,
                routingKey: envelope.Topic,
                mandatory: true,
                basicProperties: props,
                body: envelope.Payload,
                cancellationToken: cancellationToken);
        }
        catch (PublishException ex) when (ex.IsReturn)
        {
            throw new ProviderException(
                $"Message {envelope.MessageId} to '{envelope.Topic}' was not routed: " +
                (_options.UsesExchange
                    ? $"no queue is bound to exchange '{exchange}' with that routing key."
                    : $"queue '{envelope.Topic}' does not exist.") +
                " Start the consuming service first (it declares and binds its queue) or declare it in the broker.",
                ProviderName, ex);
        }
        catch (PublishException ex)
        {
            throw new ProviderException(
                $"Message {envelope.MessageId} to '{envelope.Topic}' was rejected by the broker.", ProviderName, ex);
        }
        finally
        {
            await ReturnChannelAsync(channel);
            _slots.Release();
        }
    }

    private async Task<IChannel> RentChannelAsync(CancellationToken cancellationToken)
    {
        while (_idleChannels.TryTake(out var idle))
        {
            if (idle.IsOpen) return idle;
            await idle.DisposeAsync();
        }

        var connection = await _connection.GetConnectionAsync();
        var channelOptions = new CreateChannelOptions(
            publisherConfirmationsEnabled: _options.PublisherConfirms,
            publisherConfirmationTrackingEnabled: _options.PublisherConfirms);

        var channel = await connection.CreateChannelAsync(channelOptions, cancellationToken);

        // Without confirms a returned message cannot fail the publish call: at least make it visible.
        if (!_options.PublisherConfirms)
            channel.BasicReturnAsync += OnBasicReturnAsync;

        if (_options.UsesExchange)
            await channel.ExchangeDeclareAsync(
                exchange: _options.Exchange!,
                type: _options.ExchangeType,
                durable: true,
                autoDelete: false,
                cancellationToken: cancellationToken);

        return channel;
    }

    private Task OnBasicReturnAsync(object sender, BasicReturnEventArgs args)
    {
        _logger.LogWarning(
            "PulseBus message {MessageId} was returned by RabbitMQ and lost: {ReplyCode} {ReplyText} (exchange '{Exchange}', routing key '{RoutingKey}')",
            args.BasicProperties.MessageId, args.ReplyCode, args.ReplyText, args.Exchange, args.RoutingKey);
        return Task.CompletedTask;
    }

    private async Task ReturnChannelAsync(IChannel? channel)
    {
        if (channel is null) return;

        if (channel.IsOpen && !_disposed)
            _idleChannels.Add(channel);
        else
            await channel.DisposeAsync();
    }

    /// <summary>Closes the pooled channels.</summary>
    public async ValueTask DisposeAsync()
    {
        if (_disposed) return;
        _disposed = true;

        while (_idleChannels.TryTake(out var channel))
            await channel.DisposeAsync();
    }
}

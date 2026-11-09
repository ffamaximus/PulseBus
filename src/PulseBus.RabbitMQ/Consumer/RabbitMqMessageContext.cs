#nullable enable
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using PulseBus.Abstractions;
using PulseBus.Models;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace PulseBus.RabbitMQ.Consumer;

/// <summary><see cref="IMessageContext"/> of a RabbitMQ delivery.</summary>
public class RabbitMqMessageContext : IMessageContext
{
    private readonly IChannel _channel;
    private readonly BasicDeliverEventArgs _args;
    private readonly MessageHeaders _headers;
    private int _settled;

    /// <summary>Creates the context.</summary>
    /// <param name="channel">Channel the message was delivered on.</param>
    /// <param name="args">Delivery data.</param>
    public RabbitMqMessageContext(IChannel channel, BasicDeliverEventArgs args)
    {
        _channel = channel;
        _args = args;
        _headers = ToMessageHeaders(args.BasicProperties.Headers);
    }

    /// <inheritdoc />
    public string MessageId => _args.BasicProperties.MessageId ?? string.Empty;
    /// <inheritdoc />
    public string CorrelationId => _args.BasicProperties.CorrelationId ?? string.Empty;
    /// <inheritdoc />
    public MessageHeaders Headers => _headers;

    /// <summary>True once the message was acked or rejected (by the handler or by the consumer).</summary>
    public bool IsSettled => Volatile.Read(ref _settled) == 1;

    // Ack/Nack are idempotent: a handler may call AcknowledgeAsync() and the consumer will not ack again
    // (a second ack of the same delivery tag makes RabbitMQ close the channel and stop the consumer).
    /// <inheritdoc />
    public async Task AcknowledgeAsync()
    {
        if (Interlocked.Exchange(ref _settled, 1) == 1) return;
        await _channel.BasicAckAsync(_args.DeliveryTag, multiple: false);
    }

    /// <inheritdoc />
    public async Task RejectAsync(bool requeue = false)
    {
        if (Interlocked.Exchange(ref _settled, 1) == 1) return;
        await _channel.BasicNackAsync(_args.DeliveryTag, multiple: false, requeue);
    }

    internal static MessageHeaders ToMessageHeaders(IDictionary<string, object?>? headers)
    {
        var result = new MessageHeaders();
        if (headers is null) return result;

        foreach (var (key, value) in headers)
            result[key] = value;

        return result;
    }
}

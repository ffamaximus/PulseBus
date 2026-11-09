using System;
using System.Threading;
using System.Threading.Tasks;
using PulseBus.Listeners;
using PulseBus.Models;

namespace PulseBus.Abstractions;

/// <summary>Main entry point: publish, send and subscribe to messages, whatever the provider.</summary>
public interface IMessageBus
{
    /// <summary>Publishes a message to a topic.</summary>
    /// <typeparam name="T">Message type.</typeparam>
    /// <param name="topic">Topic (queue name or routing key).</param>
    /// <param name="message">The message.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    Task PublishAsync<T>(string topic, T message, CancellationToken cancellationToken = default);

    /// <summary>
    /// Publishes with explicit metadata (message id, correlation id, extra headers).
    /// Default implementation keeps existing IMessageBus implementations (and mocks) compatible.
    /// </summary>
    Task PublishAsync<T>(string topic, T message, PublishOptions options, CancellationToken cancellationToken = default)
        => PublishAsync(topic, message, cancellationToken);

    /// <summary>Subscribes a handler to a topic.</summary>
    /// <typeparam name="T">Message type.</typeparam>
    /// <param name="topic">Topic (queue name).</param>
    /// <param name="handler">Called for every message; the message is acknowledged when it completes.</param>
    Task SubscribeAsync<T>(string topic, Func<T, IMessageContext, Task> handler);

    // Default implementation keeps existing IMessageBus implementations (and mocks) source/binary compatible.
    /// <summary>Subscribes a handler to a topic.</summary>
    /// <typeparam name="T">Message type.</typeparam>
    /// <param name="topic">Topic (queue name).</param>
    /// <param name="handler">Called for every message; the message is acknowledged when it completes.</param>
    /// <param name="cancellationToken">Cancellation token for the subscription start.</param>
    Task SubscribeAsync<T>(string topic, Func<T, IMessageContext, Task> handler, CancellationToken cancellationToken)
        => SubscribeAsync(topic, handler);

    /// <summary>Sends a command; the topic is the command type name.</summary>
    /// <param name="command">The command.</param>
    /// <param name="ct">Cancellation token.</param>
    Task SendAsync(object command, CancellationToken ct = default);

    /// <summary>
    /// Subscribes a listener manually (apps without a host, or to control when it starts). Same settings and
    /// behaviour as AddListeners(): PulseBus:Listeners &gt; attributes &gt; convention, one DI scope per message.
    /// </summary>
    Task SubscribeListenerAsync<TListener, TMessage>(IServiceProvider services, CancellationToken cancellationToken = default)
        where TListener : class
        => ListenerHost.StartAsync<TListener, TMessage>(services, cancellationToken);
}

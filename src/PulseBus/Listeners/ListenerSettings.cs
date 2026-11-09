#nullable enable
using System;
using System.Linq;
using System.Reflection;
using PulseBus.Attributes;

namespace PulseBus.Listeners;

/// <summary>
/// Final, provider-agnostic settings of a listener. Precedence: configuration/code (ListenerOptions)
/// &gt; attributes ([Queue], [Prefetch], [DeadLetter], [Retry]) &gt; convention.
/// Providers receive this and translate it to their own broker (or reject what they cannot honour).
/// </summary>
/// <param name="ListenerType">Listener class.</param>
/// <param name="MessageType">Message type.</param>
/// <param name="Queue">Queue name.</param>
/// <param name="Topic">Routing key / pattern for publish/subscribe, or <c>null</c> (queue name).</param>
/// <param name="Prefetch">Messages in flight, or <c>null</c> (provider default).</param>
/// <param name="DeadLetter">Dead-letter destination, or <c>null</c>.</param>
/// <param name="RetryAttempts">Total executions including the first one, or <c>null</c> (global retry policy).</param>
/// <param name="RetryDelaySeconds">Seconds between retries.</param>
public sealed record ListenerSettings(
    Type ListenerType,
    Type MessageType,
    string Queue,
    string? Topic,
    ushort? Prefetch,
    string? DeadLetter,
    int? RetryAttempts,
    int RetryDelaySeconds)
{
    /// <summary>Resolves the settings of a listener.</summary>
    /// <param name="listenerType">Listener class.</param>
    /// <param name="messageType">Message type.</param>
    /// <param name="config">Settings from configuration or code, if any.</param>
    public static ListenerSettings Resolve(Type listenerType, Type messageType, ListenerOptions? config)
    {
        var queueAttr = listenerType.GetCustomAttribute<QueueAttribute>();
        var prefetchAttr = listenerType.GetCustomAttribute<PrefetchAttribute>();
        var deadLetterAttr = listenerType.GetCustomAttribute<DeadLetterAttribute>();
        var retryAttr = listenerType.GetCustomAttribute<RetryAttribute>();

        return new ListenerSettings(
            ListenerType: listenerType,
            MessageType: messageType,
            Queue: FirstNonEmpty(config?.Queue, queueAttr?.Name) ?? messageType.Name,
            Topic: FirstNonEmpty(config?.Topic, queueAttr?.Topic),
            Prefetch: config?.Prefetch ?? prefetchAttr?.Count,
            DeadLetter: FirstNonEmpty(config?.DeadLetter, deadLetterAttr?.QueueName),
            RetryAttempts: config?.RetryAttempts ?? retryAttr?.Attempts,
            RetryDelaySeconds: config?.RetryDelaySeconds ?? retryAttr?.DelaySeconds ?? 0);
    }

    private static string? FirstNonEmpty(params string?[] values)
        => values.FirstOrDefault(v => !string.IsNullOrWhiteSpace(v));
}

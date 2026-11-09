using System;

namespace PulseBus.Attributes;

/// <summary>Queue the listener consumes from.</summary>
/// <param name="name">Queue name.</param>
[AttributeUsage(AttributeTargets.Class, AllowMultiple = false)]
public class QueueAttribute(string name) : Attribute
{
    /// <summary>Queue name.</summary>
    public string Name { get; } = name;

    /// <summary>
    /// Optional routing key (pattern) the queue subscribes to when the provider publishes through an
    /// exchange (publish/subscribe). Several queues can subscribe to the same topic. When not set, the
    /// queue name is used, which keeps the classic point-to-point behaviour.
    /// </summary>
    public string Topic { get; set; }
}

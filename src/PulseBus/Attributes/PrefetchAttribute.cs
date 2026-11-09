using System;

namespace PulseBus.Attributes;

/// <summary>Maximum number of messages in flight for the listener.</summary>
/// <param name="count">Messages in flight.</param>
[AttributeUsage(AttributeTargets.Class, AllowMultiple = false)]
public class PrefetchAttribute(ushort count) : Attribute
{
    /// <summary>Messages in flight.</summary>
    public ushort Count { get; } = count;
}

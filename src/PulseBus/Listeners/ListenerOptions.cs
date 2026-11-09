#nullable enable
namespace PulseBus.Listeners;

/// <summary>
/// Listener settings that can come from configuration (PulseBus:Listeners:{ListenerClassName})
/// or from code (ConfigureListener&lt;T&gt;). Same shape for every provider.
/// Any value left empty falls back to the attribute on the class, then to the convention.
/// </summary>
public class ListenerOptions
{
    /// <summary>Queue name (overrides [Queue]). Convention: the message type name.</summary>
    public string? Queue { get; set; }

    /// <summary>Routing key / pattern for publish/subscribe (overrides [Queue(Topic = ...)]). Provider dependent.</summary>
    public string? Topic { get; set; }

    /// <summary>Messages in flight per consumer (overrides [Prefetch]). Providers map it to their closest setting.</summary>
    public ushort? Prefetch { get; set; }

    /// <summary>Dead-letter destination (overrides [DeadLetter]). Provider dependent.</summary>
    public string? DeadLetter { get; set; }

    /// <summary>Total executions including the first one (overrides [Retry]). 1 = no retry.</summary>
    public int? RetryAttempts { get; set; }

    /// <summary>Seconds between retries (overrides [Retry]).</summary>
    public int? RetryDelaySeconds { get; set; }

    /// <summary>Set to false to keep a discovered listener from starting in this environment.</summary>
    public bool Enabled { get; set; } = true;
}

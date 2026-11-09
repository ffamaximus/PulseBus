namespace PulseBus.Outbox.Abstractions;

/// <summary>An event stored in the outbox, waiting to be published.</summary>
public interface IOutboxMessage
{
    /// <summary>Outbox message id.</summary>
    Guid Id { get; }
    /// <summary>Event type name, used to deserialize it.</summary>
    string Type { get; }
    /// <summary>Serialized event.</summary>
    string Payload { get; }
    /// <summary>UTC date it was stored.</summary>
    DateTime CreatedAt { get; }
    /// <summary>UTC date it was published, or <c>null</c> while pending.</summary>
    DateTime? ProcessedAt { get; }
}
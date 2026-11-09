namespace PulseBus.Outbox.Abstractions;

/// <summary>Serializes outbox events to text and back.</summary>
public interface IOutboxSerializer
{
    /// <summary>Serializes an event.</summary>
    /// <param name="evt">The event.</param>
    string Serialize(object evt);
    /// <summary>Deserializes an event.</summary>
    /// <param name="payload">Serialized event.</param>
    /// <param name="type">Event type name.</param>
    object Deserialize(string payload, string type);
}
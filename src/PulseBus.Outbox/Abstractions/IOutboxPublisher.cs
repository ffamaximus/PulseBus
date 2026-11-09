namespace PulseBus.Outbox.Abstractions;

/// <summary>Publishes an outbox event to the broker. Must be provided by the application.</summary>
public interface IOutboxPublisher
{
    /// <summary>Publishes an event.</summary>
    /// <param name="evt">The deserialized event.</param>
    /// <param name="ct">Cancellation token.</param>
    Task PublishAsync(object evt, CancellationToken ct);
}
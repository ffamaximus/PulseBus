namespace PulseBus.Saga.Abstractions;

/// <summary>
/// A running saga instance: a long-lived process that reacts to events and keeps its own state.
/// </summary>
public interface ISaga
{
    /// <summary>Current persisted state of this saga instance.</summary>
    ISagaState State { get; }

    /// <summary>Handles an event that belongs to this saga instance.</summary>
    /// <param name="evt">The received event.</param>
    /// <param name="metadata">Correlation id and headers of the event.</param>
    /// <param name="ct">Cancellation token.</param>
    Task HandleEventAsync(object evt, SagaEventMetadata metadata, CancellationToken ct);
}

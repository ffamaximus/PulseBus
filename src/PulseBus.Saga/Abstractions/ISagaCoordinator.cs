namespace PulseBus.Saga.Abstractions;

/// <summary>
/// Routes incoming events to the saga definitions that react to them, executes the matching step
/// and persists the saga state.
/// </summary>
public interface ISagaCoordinator
{
    /// <summary>Processes an event for every saga definition that has a step for its type.</summary>
    /// <param name="evt">The received event.</param>
    /// <param name="metadata">Correlation id (saga instance id) and headers of the event.</param>
    /// <param name="ct">Cancellation token.</param>
    Task HandleEventAsync(object evt, SagaEventMetadata metadata, CancellationToken ct);
}

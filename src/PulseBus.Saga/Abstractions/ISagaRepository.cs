namespace PulseBus.Saga.Abstractions;

/// <summary>Persistence for saga state.</summary>
public interface ISagaRepository
{
    /// <summary>Loads the state of a saga instance.</summary>
    /// <param name="id">Saga instance id (the correlation id of its events).</param>
    /// <param name="stateType">Type of the state to load.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The state, or <c>null</c> when the saga instance does not exist yet.</returns>
    Task<ISagaState?> GetAsync(Guid id, Type stateType, CancellationToken ct);

    /// <summary>Creates or updates the state of a saga instance.</summary>
    /// <param name="state">The state to save.</param>
    /// <param name="ct">Cancellation token.</param>
    Task SaveAsync(ISagaState state, CancellationToken ct);
}

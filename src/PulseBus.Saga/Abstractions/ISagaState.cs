namespace PulseBus.Saga.Abstractions;

/// <summary>State persisted for every saga instance.</summary>
public interface ISagaState
{
    /// <summary>Saga instance id; equals the correlation id of its events.</summary>
    Guid Id { get; set; }

    /// <summary>Lifecycle status, e.g. "Running" or "Completed".</summary>
    string Status { get; set; }

    /// <summary>UTC date the saga instance was created.</summary>
    DateTime CreatedAt { get; set; }

    /// <summary>UTC date of the last state change.</summary>
    DateTime UpdatedAt { get; set; }
}

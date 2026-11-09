using PulseBus.Saga.Abstractions;

namespace PulseBus.Saga.Persistence;

/// <summary>Saga state row persisted by <see cref="EfCoreSagaRepository"/>.</summary>
public class SagaStateEntity : ISagaState
{
    /// <inheritdoc />
    public Guid Id { get; set; }

    /// <inheritdoc />
    public string Status { get; set; } = "Running";

    /// <inheritdoc />
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    /// <inheritdoc />
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    /// <summary>Saga-specific data, serialized as JSON.</summary>
    public string Data { get; set; } = "{}";
}

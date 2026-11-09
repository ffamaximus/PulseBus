namespace PulseBus.Outbox.Abstractions;

/// <summary>Storage of outbox messages.</summary>
public interface IOutboxStore
{
    /// <summary>Stores a message.</summary>
    /// <param name="message">The message.</param>
    /// <param name="ct">Cancellation token.</param>
    Task AddAsync(IOutboxMessage message, CancellationToken ct);
    /// <summary>Returns the oldest pending messages.</summary>
    /// <param name="max">Maximum number of messages.</param>
    /// <param name="ct">Cancellation token.</param>
    Task<IReadOnlyList<IOutboxMessage>> GetPendingAsync(int max, CancellationToken ct);
    /// <summary>Marks a message as published.</summary>
    /// <param name="id">Outbox message id.</param>
    /// <param name="ct">Cancellation token.</param>
    Task MarkAsProcessedAsync(Guid id, CancellationToken ct);
}
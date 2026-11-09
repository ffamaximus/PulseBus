namespace PulseBus.Outbox.Abstractions;

/// <summary>Publishes pending outbox messages.</summary>
public interface IOutboxProcessor
{
    /// <summary>Publishes one batch of pending messages.</summary>
    /// <param name="ct">Cancellation token.</param>
    Task ProcessAsync(CancellationToken ct);
}
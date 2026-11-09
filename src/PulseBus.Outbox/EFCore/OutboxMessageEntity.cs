using PulseBus.Outbox.Abstractions;

namespace PulseBus.Outbox.EFCore;

/// <summary>Outbox message row.</summary>
public class OutboxMessageEntity : IOutboxMessage
{
    /// <inheritdoc />
    public Guid Id { get; set; }
    /// <inheritdoc />
    public string Type { get; set; } = default!;
    /// <inheritdoc />
    public string Payload { get; set; } = default!;
    /// <inheritdoc />
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    /// <inheritdoc />
    public DateTime? ProcessedAt { get; set; }
}
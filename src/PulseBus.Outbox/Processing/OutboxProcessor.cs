using PulseBus.Outbox.Abstractions;

namespace PulseBus.Outbox.Processing;

/// <summary>Default <see cref="IOutboxProcessor"/>: reads pending messages, publishes them and marks them as processed.</summary>
/// <param name="store">Outbox store.</param>
/// <param name="serializer">Outbox serializer.</param>
/// <param name="publisher">Publisher that sends the events.</param>
public class OutboxProcessor(
    IOutboxStore store,
    IOutboxSerializer serializer,
    IOutboxPublisher publisher)
    : IOutboxProcessor
{
    /// <inheritdoc />
    public async Task ProcessAsync(CancellationToken ct)
    {
        var messages = await store.GetPendingAsync(50, ct);

        foreach (var msg in messages)
        {
            var evt = serializer.Deserialize(msg.Payload, msg.Type);

            await publisher.PublishAsync(evt, ct);

            await store.MarkAsProcessedAsync(msg.Id, ct);
        }
    }
}
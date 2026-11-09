using Microsoft.Extensions.Hosting;
using PulseBus.Outbox.Abstractions;

namespace PulseBus.Outbox.Processing;

/// <summary>Hosted service that runs the outbox processor periodically.</summary>
/// <param name="processor">The outbox processor.</param>
public class OutboxBackgroundService(IOutboxProcessor processor) : BackgroundService
{
    /// <inheritdoc />
    protected override async Task ExecuteAsync(CancellationToken ct)
    {
        while (!ct.IsCancellationRequested)
        {
            await processor.ProcessAsync(ct);
            await Task.Delay(500, ct);
        }
    }
}
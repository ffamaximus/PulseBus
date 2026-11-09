#nullable enable
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using PulseBus.Abstractions;
using PulseBus.Models;
using PulseBus.Pipeline;

namespace PulseBus.Extensions.Middlewares;

/// <summary>
/// Skips messages whose MessageId was already processed successfully. The store comes from the constructor,
/// then DI (IIdempotencyStore), then BusOptions.IdempotencyStore (set by UseInMemoryIdempotency()).
/// </summary>
public class IdempotencyMiddleware(IIdempotencyStore? store = null) : IMessageMiddleware
{
    /// <inheritdoc />
    public async Task InvokeAsync(MiddlewareContext context, MiddlewareDelegate next)
    {
        var idempotencyStore = store
            ?? context.Services?.GetService<IIdempotencyStore>()
            ?? context.Services?.GetService<BusOptions>()?.IdempotencyStore;

        var messageId = context.Envelope.MessageId;
        if (idempotencyStore is null || string.IsNullOrEmpty(messageId))
        {
            await next(context);
            return;
        }

        if (await idempotencyStore.ExistsAsync(messageId))
        {
            var logger = context.Services?.GetService<ILogger<IdempotencyMiddleware>>() ?? (ILogger)NullLogger.Instance;
            logger.LogInformation("Message {MessageId} was already processed; skipping duplicate", messageId);
            return; // acknowledged by the consumer without running the handler again
        }

        await next(context);
        await idempotencyStore.MarkAsync(messageId);
    }
}

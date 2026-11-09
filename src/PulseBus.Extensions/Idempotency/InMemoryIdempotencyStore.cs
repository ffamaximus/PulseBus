using System.Collections.Concurrent;
using System.Threading.Tasks;
using PulseBus.Abstractions;

namespace PulseBus.Extensions.Idempotency;

/// <summary>Per-process idempotency store (thread-safe). Use a shared store (Redis, database) when running several instances.</summary>
public class InMemoryIdempotencyStore : IIdempotencyStore
{
    private readonly ConcurrentDictionary<string, byte> _processed = new();

    /// <inheritdoc />
    public Task<bool> ExistsAsync(string messageId)
        => Task.FromResult(_processed.ContainsKey(messageId));

    /// <inheritdoc />
    public Task MarkAsync(string messageId)
    {
        _processed.TryAdd(messageId, 0);
        return Task.CompletedTask;
    }
}

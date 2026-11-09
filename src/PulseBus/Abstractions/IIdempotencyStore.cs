using System.Threading.Tasks;

namespace PulseBus.Abstractions;

/// <summary>Remembers processed message ids so duplicates can be skipped.</summary>
public interface IIdempotencyStore
{
    /// <summary>Returns <c>true</c> when the message id was already processed.</summary>
    /// <param name="messageId">Message id.</param>
    Task<bool> ExistsAsync(string messageId);
    /// <summary>Marks the message id as processed.</summary>
    /// <param name="messageId">Message id.</param>
    Task MarkAsync(string messageId);
}
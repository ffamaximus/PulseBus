namespace PulseBus.Abstractions;

/// <summary>
/// Marker for retry middlewares. When a listener declares its own retry ([Retry] or
/// PulseBus:Listeners:{Name}:RetryAttempts), global retry middlewares are skipped for that listener,
/// so retries never multiply (global x listener).
/// </summary>
public interface IRetryMiddleware : IMessageMiddleware
{
}

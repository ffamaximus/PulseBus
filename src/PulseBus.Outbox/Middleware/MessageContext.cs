using PulseBus.Pipeline;

namespace PulseBus.Outbox.Middleware;

/// <summary>Middleware context that carries an outgoing event for the outbox.</summary>
/// <param name="message">The event.</param>
/// <param name="metadata">Additional metadata; empty when <c>null</c>.</param>
/// <param name="cancellationToken">Cancellation token.</param>
public class MessageContext(
    object message,
    IDictionary<string, object>? metadata,
    CancellationToken cancellationToken)
    : MiddlewareContext
{
    /// <summary>The event.</summary>
    public object Message { get; } = message;
    /// <summary>Additional metadata.</summary>
    public IDictionary<string, object> Metadata { get; } = metadata ?? new Dictionary<string, object>();
    /// <summary>Cancellation token.</summary>
    public CancellationToken CancellationToken { get; } = cancellationToken;
}


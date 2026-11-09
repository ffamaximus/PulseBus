namespace PulseBus.Saga.Abstractions;

/// <summary>Metadata that travels with an event handled by a saga.</summary>
/// <param name="correlationId">Saga instance id the event belongs to.</param>
/// <param name="headers">Message headers; an empty dictionary when <c>null</c>.</param>
public class SagaEventMetadata(Guid correlationId, IDictionary<string, object>? headers = null)
{
    /// <summary>Saga instance id the event belongs to.</summary>
    public Guid CorrelationId { get; } = correlationId;

    /// <summary>Message headers.</summary>
    public IDictionary<string, object> Headers { get; } = headers ?? new Dictionary<string, object>();
}

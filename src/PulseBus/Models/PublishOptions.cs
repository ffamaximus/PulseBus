#nullable enable
namespace PulseBus.Models;

/// <summary>Optional per-message metadata. Anything not set is generated or propagated automatically.</summary>
public class PublishOptions
{
    /// <summary>Message id. Default: a new GUID. Set it to reuse the id of your domain/integration event.</summary>
    public string? MessageId { get; set; }

    /// <summary>
    /// Correlation id. Default: the correlation id of the message being handled (when publishing from a
    /// handler), otherwise the current trace id, otherwise a new GUID.
    /// </summary>
    public string? CorrelationId { get; set; }

    /// <summary>Extra headers sent with the message.</summary>
    public MessageHeaders Headers { get; set; } = new();
}

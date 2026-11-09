namespace PulseBus.Models;

/// <summary>A message as it travels through the transport: payload plus metadata.</summary>
public class MessageEnvelope
{
    /// <summary>Message id.</summary>
    public string MessageId { get; set; }
    /// <summary>Correlation id.</summary>
    public string CorrelationId { get; set; }
    /// <summary>Topic (queue name or routing key).</summary>
    public string Topic { get; set; }
    /// <summary>Serialized message.</summary>
    public byte[] Payload { get; set; }
    /// <summary>Message headers.</summary>
    public MessageHeaders Headers { get; set; } = new();
}

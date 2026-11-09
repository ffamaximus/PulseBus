using System.Threading.Tasks;
using PulseBus.Models;

namespace PulseBus.Abstractions;

/// <summary>Metadata of a received message and its settlement (acknowledge / reject).</summary>
public interface IMessageContext
{
    /// <summary>Message id.</summary>
    string MessageId { get; }
    /// <summary>Correlation id (propagated to messages published while handling this one).</summary>
    string CorrelationId { get; }
    /// <summary>Message headers (see <see cref="MessageHeadersExtensions.GetString"/> for text values).</summary>
    MessageHeaders Headers { get; }
    /// <summary>Acknowledges the message. Done automatically when the handler succeeds; calling it twice is safe.</summary>
    Task AcknowledgeAsync();
    /// <summary>Rejects the message. Without requeue it goes to the dead-letter queue, if one is configured.</summary>
    /// <param name="requeue">Put the message back in the queue.</param>
    Task RejectAsync(bool requeue = false);
}
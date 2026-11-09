using System.Threading;
using System.Threading.Tasks;
using PulseBus.Models;

namespace PulseBus.Abstractions;

/// <summary>Sends messages to the broker.</summary>
public interface IMessageProducer
{
    /// <summary>Sends a message.</summary>
    /// <param name="envelope">Message and metadata to send.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    Task ProduceAsync(MessageEnvelope envelope, CancellationToken cancellationToken = default);
}
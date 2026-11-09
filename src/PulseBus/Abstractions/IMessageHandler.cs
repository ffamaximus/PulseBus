using System.Threading.Tasks;

namespace PulseBus.Abstractions;

/// <summary>
/// Optional typed contract for listeners. Implementing it is not required: a class exposing
/// <c>public Task HandleAsync(TMessage message, IMessageContext context)</c> works too, and its
/// signature is validated when the listener is subscribed (not when the first message arrives).
/// </summary>
public interface IMessageHandler<in TMessage>
{
    /// <summary>Handles a message.</summary>
    /// <param name="message">The deserialized message.</param>
    /// <param name="context">Message metadata and settlement.</param>
    Task HandleAsync(TMessage message, IMessageContext context);
}

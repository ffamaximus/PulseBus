using System;
using System.Threading.Tasks;
using PulseBus.Abstractions;
using PulseBus.Models;

namespace PulseBus.Listeners;

/// <summary>
/// Implemented by providers (next to IBusProvider) to honour listener settings: prefetch, dead letter,
/// topic... Throw a PulseBusException for settings the broker cannot honour, so the app fails at startup
/// with a clear message instead of misbehaving at runtime. Providers that do not implement it still run
/// listeners on a plain queue (IBusProvider.CreateConsumer).
/// </summary>
public interface IListenerConsumerFactory
{
    /// <summary>Creates a consumer that honours the listener settings (not started).</summary>
    /// <param name="settings">Resolved listener settings.</param>
    /// <param name="handler">Called for every received message.</param>
    IMessageConsumer CreateListenerConsumer(ListenerSettings settings, Func<MessageEnvelope, IMessageContext, Task> handler);
}

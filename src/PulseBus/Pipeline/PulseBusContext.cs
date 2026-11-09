#nullable enable
using System.Threading;
using PulseBus.Abstractions;

namespace PulseBus.Pipeline;

/// <summary>Ambient access to the message being handled in the current async flow (null outside a handler).</summary>
public static class PulseBusContext
{
    private static readonly AsyncLocal<IMessageContext?> CurrentContext = new();

    /// <summary>The message being handled, or <c>null</c> outside a handler.</summary>
    public static IMessageContext? Current
    {
        get => CurrentContext.Value;
        internal set => CurrentContext.Value = value;
    }
}

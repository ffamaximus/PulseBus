#nullable enable
using System;
using System.Reflection;
using System.Threading.Tasks;
using PulseBus.Abstractions;
using PulseBus.Exceptions;

namespace PulseBus.Listeners;

/// <summary>Builds strongly typed delegates to call listeners.</summary>
public static class ListenerInvoker
{
    /// <summary>
    /// Returns a strongly typed delegate that calls the listener. Resolved once, at subscription time:
    /// signature errors surface immediately and there is no per-message reflection or <c>dynamic</c>.
    /// </summary>
    public static Func<TListener, TMessage, IMessageContext, Task> Create<TListener, TMessage>()
        where TListener : class
    {
        if (typeof(IMessageHandler<TMessage>).IsAssignableFrom(typeof(TListener)))
            return static (listener, message, context) =>
                ((IMessageHandler<TMessage>)listener).HandleAsync(message, context);

        var method = typeof(TListener).GetMethod(
            "HandleAsync",
            BindingFlags.Public | BindingFlags.Instance,
            binder: null,
            types: new[] { typeof(TMessage), typeof(IMessageContext) },
            modifiers: null);

        if (method is null || method.ReturnType != typeof(Task))
            throw new PulseBusException(
                $"{typeof(TListener).FullName} must implement IMessageHandler<{typeof(TMessage).Name}> " +
                $"or expose 'public Task HandleAsync({typeof(TMessage).Name} message, IMessageContext context)'.");

        return (Func<TListener, TMessage, IMessageContext, Task>)Delegate.CreateDelegate(
            typeof(Func<TListener, TMessage, IMessageContext, Task>), method);
    }
}

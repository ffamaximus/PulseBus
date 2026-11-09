#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using PulseBus.Abstractions;
using PulseBus.Attributes;
using PulseBus.Exceptions;

namespace PulseBus.Listeners;

internal sealed record ListenerRegistration(Type ListenerType, Type MessageType, bool Explicit)
{
    public bool HasQueueAttribute => ListenerType.GetCustomAttribute<QueueAttribute>() is not null;
}

/// <summary>Listeners discovered or registered at configuration time; started by the hosted service.</summary>
internal sealed class ListenerRegistry
{
    private readonly List<ListenerRegistration> _registrations = new();

    public IReadOnlyList<ListenerRegistration> Registrations => _registrations;

    public void Add(Type listenerType, Type messageType, bool isExplicit)
    {
        var existing = _registrations.FindIndex(r => r.ListenerType == listenerType && r.MessageType == messageType);
        if (existing >= 0)
        {
            if (isExplicit) _registrations[existing] = _registrations[existing] with { Explicit = true };
            return;
        }

        _registrations.Add(new ListenerRegistration(listenerType, messageType, isExplicit));
    }

    public void Scan(Assembly assembly)
    {
        foreach (var type in GetLoadableTypes(assembly))
        {
            if (!type.IsClass || type.IsAbstract || type.IsGenericTypeDefinition) continue;

            var hasQueue = type.GetCustomAttribute<QueueAttribute>() is not null;
            if (!hasQueue && !HandlerInterfaces(type).Any()) continue;

            var messageType = ResolveMessageType(type)
                ?? throw new PulseBusException(
                    $"{type.FullName} has [Queue] but no handler. Implement IMessageHandler<TMessage> " +
                    "or add 'public Task HandleAsync(TMessage message, IMessageContext context)'.");

            Add(type, messageType, isExplicit: false);
        }
    }

    private static Type? ResolveMessageType(Type listenerType)
    {
        var fromInterfaces = HandlerInterfaces(listenerType).Distinct().ToList();
        if (fromInterfaces.Count > 1)
            throw TooManyMessageTypes(listenerType);
        if (fromInterfaces.Count == 1)
            return fromInterfaces[0];

        var fromConvention = listenerType.GetMethods(BindingFlags.Public | BindingFlags.Instance)
            .Where(m => m.Name == "HandleAsync" && m.ReturnType == typeof(Task))
            .Select(m => m.GetParameters())
            .Where(p => p.Length == 2 && p[1].ParameterType == typeof(IMessageContext))
            .Select(p => p[0].ParameterType)
            .Distinct()
            .ToList();

        if (fromConvention.Count > 1)
            throw TooManyMessageTypes(listenerType);

        return fromConvention.Count == 1 ? fromConvention[0] : null;
    }

    private static IEnumerable<Type> HandlerInterfaces(Type type)
        => type.GetInterfaces()
            .Where(i => i.IsGenericType && i.GetGenericTypeDefinition() == typeof(IMessageHandler<>))
            .Select(i => i.GetGenericArguments()[0]);

    private static PulseBusException TooManyMessageTypes(Type listenerType)
        => new($"{listenerType.FullName} handles several message types, but a queue carries a single message type. " +
               "Split it into one listener per message, or register it explicitly with AddListener<TListener, TMessage>().");

    private static IEnumerable<Type> GetLoadableTypes(Assembly assembly)
    {
        try
        {
            return assembly.GetTypes();
        }
        catch (ReflectionTypeLoadException ex)
        {
            return ex.Types.Where(t => t is not null)!;
        }
    }
}

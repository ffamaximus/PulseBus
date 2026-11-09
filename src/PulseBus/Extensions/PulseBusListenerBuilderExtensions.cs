using System;
using System.Linq;
using System.Reflection;
using Microsoft.Extensions.DependencyInjection;
using PulseBus.Builders;
using PulseBus.Exceptions;
using PulseBus.Listeners;

namespace PulseBus.Extensions;

/// <summary>Listener registration and settings — identical for every provider.</summary>
public static class PulseBusListenerBuilderExtensions
{
    /// <summary>
    /// Discovers listeners in the given assemblies (default: the entry assembly) and starts them with the host.
    /// A class is a listener when it has [Queue] or an entry in PulseBus:Listeners, and implements
    /// IMessageHandler&lt;T&gt; or exposes public Task HandleAsync(T, IMessageContext).
    /// </summary>
    public static PulseBusBuilder AddListeners(this PulseBusBuilder builder, params Assembly[] assemblies)
    {
        if (assemblies is null || assemblies.Length == 0)
            assemblies = new[]
            {
                Assembly.GetEntryAssembly()
                ?? throw new PulseBusException("No entry assembly found. Pass the assemblies to scan to AddListeners(...).")
            };

        var registry = GetOrAddRegistry(builder.Services);
        foreach (var assembly in assemblies.Distinct())
            registry.Scan(assembly);

        return builder;
    }

    /// <summary>Registers one listener explicitly; it is started with the host.</summary>
    public static PulseBusBuilder AddListener<TListener, TMessage>(this PulseBusBuilder builder)
        where TListener : class
    {
        GetOrAddRegistry(builder.Services).Add(typeof(TListener), typeof(TMessage), isExplicit: true);
        return builder;
    }

    /// <summary>
    /// Sets listener settings in code (same keys as PulseBus:Listeners:{Name} in configuration).
    /// Runs after the configuration file is read, so it wins over it.
    /// </summary>
    public static PulseBusBuilder ConfigureListener<TListener>(this PulseBusBuilder builder, Action<ListenerOptions> configure)
    {
        var name = typeof(TListener).Name;
        if (!builder.Options.Listeners.TryGetValue(name, out var options))
        {
            options = new ListenerOptions();
            builder.Options.Listeners[name] = options;
        }

        configure(options);
        return builder;
    }

    private static ListenerRegistry GetOrAddRegistry(IServiceCollection services)
    {
        var existing = services
            .FirstOrDefault(d => d.ServiceType == typeof(ListenerRegistry))?
            .ImplementationInstance as ListenerRegistry;

        if (existing is not null) return existing;

        var registry = new ListenerRegistry();
        services.AddSingleton(registry);
        services.AddHostedService<PulseBusListenersHostedService>();
        return registry;
    }
}

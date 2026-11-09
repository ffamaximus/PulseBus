using System;
using System.Collections.Generic;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using PulseBus.Abstractions;
using PulseBus.Builders;
using PulseBus.Listeners;
using PulseBus.Models;
using PulseBus.Serialization;

namespace PulseBus.Extensions;

/// <summary>Registration of PulseBus in the service collection.</summary>
public static class ServiceCollectionExtensions
{
    /// <summary>Configuration section read by <c>AddPulseBus(configuration, ...)</c>.</summary>
    public const string ConfigurationSection = "PulseBus";

    /// <summary>Adds PulseBus configured in code.</summary>
    public static IServiceCollection AddPulseBus(
        this IServiceCollection services,
        Action<PulseBusBuilder> configure)
        => AddPulseBusCore(services, configuration: null, configure);

    /// <summary>
    /// Adds PulseBus reading the "PulseBus" section of the configuration (appsettings.json, environment...):
    /// "PulseBus:Listeners" for every listener and "PulseBus:{Provider}" for the provider
    /// (e.g. bus.UseRabbitMq() reads "PulseBus:RabbitMq"). Accepts the root configuration or the section itself.
    /// Code in <paramref name="configure"/> runs after binding, so it can override file values.
    /// </summary>
    public static IServiceCollection AddPulseBus(
        this IServiceCollection services,
        IConfiguration configuration,
        Action<PulseBusBuilder> configure = null)
    {
        var section = configuration.GetSection(ConfigurationSection);
        return AddPulseBusCore(services, section.Exists() ? section : configuration, configure);
    }

    private static IServiceCollection AddPulseBusCore(
        IServiceCollection services,
        IConfiguration configuration,
        Action<PulseBusBuilder> configure)
    {
        var builder = new PulseBusBuilder(services) { Configuration = configuration };

        if (configuration is not null)
        {
            var listeners = configuration.GetSection("Listeners").Get<Dictionary<string, ListenerOptions>>();
            if (listeners is not null)
                foreach (var (name, listenerOptions) in listeners)
                    builder.Options.Listeners[name] = listenerOptions;
        }

        configure?.Invoke(builder);

        services.AddSingleton(builder.Options);

        services.AddSingleton<IMessageBus>(sp =>
        {
            var options = sp.GetRequiredService<BusOptions>();
            return new DefaultMessageBus(options, sp);
        });

        // JSON (System.Text.Json) unless UseSerializer / ConfigureJson chose another one.
        builder.Options.Serializer ??= new JsonMessageSerializer();

        return services;
    }
}

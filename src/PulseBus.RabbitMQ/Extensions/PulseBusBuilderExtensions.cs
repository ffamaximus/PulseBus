#nullable enable
using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using PulseBus.Abstractions;
using PulseBus.Builders;
using PulseBus.Exceptions;
using PulseBus.Listeners;
using PulseBus.RabbitMQ.Connection;
using PulseBus.RabbitMQ.Provider;

namespace PulseBus.RabbitMQ.Extensions;

/// <summary>RabbitMQ registration for PulseBus.</summary>
public static class PulseBusRabbitMqExtensions
{
    private const string SectionName = "RabbitMq";

    /// <summary>
    /// Configures RabbitMQ. When the bus was added with AddPulseBus(configuration, ...), the
    /// "PulseBus:RabbitMq" section is applied first; <paramref name="configure"/> then overrides it in code.
    /// Both are optional, so UseRabbitMq() (file only) and UseRabbitMq(o => ...) (code only) work.
    /// </summary>
    public static PulseBusBuilder UseRabbitMq(
        this PulseBusBuilder builder,
        Action<RabbitMqConnectionOptions>? configure = null)
        => Register(builder, builder.Configuration?.GetSection(SectionName), configure);

    /// <summary>
    /// Configures RabbitMQ from an explicit configuration. Accepts the configuration root, the "PulseBus"
    /// section or the "PulseBus:RabbitMq" section itself; <paramref name="configure"/> overrides it in code.
    /// </summary>
    public static PulseBusBuilder UseRabbitMq(
        this PulseBusBuilder builder,
        IConfiguration configuration,
        Action<RabbitMqConnectionOptions>? configure = null)
    {
        IConfiguration section = configuration;
        var full = configuration.GetSection("PulseBus:" + SectionName);
        var relative = configuration.GetSection(SectionName);
        if (full.Exists()) section = full;
        else if (relative.Exists()) section = relative;

        return Register(builder, section, configure);
    }

    private static PulseBusBuilder Register(
        PulseBusBuilder builder,
        IConfiguration? section,
        Action<RabbitMqConnectionOptions>? configure)
    {
        var rmqOptions = new RabbitMqConnectionOptions();
        section?.Bind(rmqOptions);
        configure?.Invoke(rmqOptions);

        if (string.IsNullOrWhiteSpace(rmqOptions.Host))
            throw new PulseBusException(
                "RabbitMQ Host is not configured. Set \"PulseBus:RabbitMq:Host\" in configuration " +
                "(with AddPulseBus(configuration, ...)) or options.Host in UseRabbitMq(options => ...).");

        builder.Services.AddSingleton(rmqOptions);
        builder.Services.AddSingleton<RabbitMqConnection>();
        builder.Services.AddSingleton<IBusProvider>(sp => new RabbitMqBusProvider(
            sp.GetRequiredService<RabbitMqConnection>(),
            sp.GetService<ILoggerFactory>()));

        return builder;
    }

    /// <summary>Subscribes a listener. Obsolete: use <see cref="IMessageBus.SubscribeListenerAsync{TListener, TMessage}"/>.</summary>
    /// <typeparam name="TListener">Listener class.</typeparam>
    /// <typeparam name="TMessage">Message type.</typeparam>
    /// <param name="bus">The bus.</param>
    /// <param name="services">Root service provider.</param>
    [Obsolete("Use IMessageBus.SubscribeListenerAsync<TListener, TMessage>(services) (provider-agnostic) or AddListeners().")]
    public static Task SubscribeListenerAsync<TListener, TMessage>(
        this IMessageBus bus,
        IServiceProvider services)
        where TListener : class
        => ListenerHost.StartAsync<TListener, TMessage>(services, CancellationToken.None);
}

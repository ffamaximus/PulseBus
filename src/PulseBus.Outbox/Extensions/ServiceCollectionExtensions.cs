using Microsoft.Extensions.DependencyInjection;
using PulseBus.Outbox.Abstractions;
using PulseBus.Outbox.EFCore;
using PulseBus.Outbox.Processing;

namespace PulseBus.Outbox.Extensions;

/// <summary>Registration of the PulseBus outbox.</summary>
public static class OutboxServiceCollectionExtensions
{
    /// <summary>Registers the EF Core outbox store, serializer, processor and background service.</summary>
    /// <param name="services">The service collection.</param>
    /// <param name="configure">Outbox settings.</param>
    /// <returns>The same service collection, for chaining.</returns>
    public static IServiceCollection AddPulseBusOutbox(
        this IServiceCollection services,
        Action<OutboxOptions>? configure = null)
    {
        services.AddScoped<IOutboxStore, EfCoreOutboxStore>();
        services.AddSingleton<IOutboxSerializer, JsonOutboxSerializer>();
        services.AddScoped<IOutboxProcessor, OutboxProcessor>();
        services.AddHostedService<OutboxBackgroundService>();

        configure?.Invoke(new OutboxOptions());

        return services;
    }
}
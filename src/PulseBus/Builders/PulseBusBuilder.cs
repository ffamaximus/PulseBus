using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using PulseBus.Models;

namespace PulseBus.Builders;

/// <summary>Configures PulseBus inside <c>AddPulseBus</c>: provider, serializer, middlewares and listeners.</summary>
/// <param name="services">The application service collection.</param>
public class PulseBusBuilder(IServiceCollection services)
{
    /// <summary>The application service collection.</summary>
    public IServiceCollection Services { get; } = services;
    /// <summary>Bus options being configured.</summary>
    public BusOptions Options { get; } = new();

    /// <summary>
    /// The "PulseBus" configuration section when the bus was added with AddPulseBus(configuration, ...).
    /// Providers read their own sub-section from it (e.g. UseRabbitMq() reads "RabbitMq").
    /// </summary>
    public IConfiguration Configuration { get; internal set; }
}

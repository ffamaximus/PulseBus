using Microsoft.Extensions.DependencyInjection;

namespace PulseBus.Saga.Extensions;

/// <summary>Dependency injection registration for PulseBus sagas.</summary>
public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Registers saga support. Not implemented yet: it does not register any service
    /// (the package is not published until it is).
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <returns>The same service collection, for chaining.</returns>
    public static IServiceCollection AddSaga(this IServiceCollection services)
    {
        return services;
    }
}

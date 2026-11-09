using System.Linq;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using PulseBus.Builders;
using PulseBus.Extensions.Idempotency;
using PulseBus.Extensions.Middlewares;
using PulseBus.Extensions.RetryPolicies;
using PulseBus.Extensions.Serialization;

namespace PulseBus.Extensions.Extensions;

/// <summary>Builder extensions of the PulseBus.Extensions package.</summary>
public static class PulseBusBuilderExtensions
{
    /// <summary>JSON serializer + exponential retry + in-memory idempotency + logging.</summary>
    /// <param name="builder">The PulseBus builder.</param>
    /// <returns>The same builder, for chaining.</returns>
    public static PulseBusBuilder AddDefaultExtensions(this PulseBusBuilder builder)
    {
        builder.UseJsonSerializer();
        builder.UseExponentialRetry();
        builder.UseInMemoryIdempotency();
        builder.UseLogging();
        return builder;
    }
    
    /// <summary>Uses the JSON serializer (System.Text.Json) with default options.</summary>
    /// <param name="builder">The PulseBus builder.</param>
    public static void UseJsonSerializer(this PulseBusBuilder builder)
    {
        builder.Options.Serializer = new JsonMessageSerializer();
    }
    
    /// <summary>
    /// Retries failed messages with exponential backoff (1s, 2s, 4s...). Adds the RetryMiddleware once.
    /// Listeners with their own [Retry] keep their own policy instead.
    /// </summary>
    public static void UseExponentialRetry(this PulseBusBuilder builder, int maxRetries = 5)
    {
        builder.Options.RetryPolicy = new ExponentialRetryPolicy(maxRetries);
        if (!builder.Options.Middlewares.OfType<RetryMiddleware>().Any())
            builder.Options.Middlewares.Add(new RetryMiddleware());
    }
    
    /// <summary>Logs every processed message (LoggingMiddleware).</summary>
    /// <param name="builder">The PulseBus builder.</param>
    public static void UseLogging(this PulseBusBuilder builder)
    {
        builder.Options.Middlewares.Add(new LoggingMiddleware());
    }
    
    /// <summary>Skips duplicated messages (same MessageId) within this process. Adds the IdempotencyMiddleware once.</summary>
    public static void UseInMemoryIdempotency(this PulseBusBuilder builder)
    {
        builder.Options.IdempotencyStore = new InMemoryIdempotencyStore();
        if (!builder.Options.Middlewares.OfType<IdempotencyMiddleware>().Any())
            builder.Options.Middlewares.Add(new IdempotencyMiddleware());
    }
}
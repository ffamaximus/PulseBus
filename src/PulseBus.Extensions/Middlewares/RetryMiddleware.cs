#nullable enable
using System;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using PulseBus.Abstractions;
using PulseBus.Exceptions;
using PulseBus.Models;
using PulseBus.Pipeline;

namespace PulseBus.Extensions.Middlewares;

/// <summary>
/// Retries the rest of the pipeline. Policy lookup order: the policy passed to the constructor,
/// an IMessageRetryPolicy registered in DI, then BusOptions.RetryPolicy (set by UseExponentialRetry()).
/// </summary>
public class RetryMiddleware(IMessageRetryPolicy? policy = null) : IRetryMiddleware
{
    /// <inheritdoc />
    public async Task InvokeAsync(MiddlewareContext context, MiddlewareDelegate next)
    {
        var retryPolicy = policy
            ?? context.Services?.GetService<IMessageRetryPolicy>()
            ?? context.Services?.GetService<BusOptions>()?.RetryPolicy
            ?? throw new PulseBusException(
                "RetryMiddleware has no retry policy. Pass one to the constructor, call UseExponentialRetry() or register IMessageRetryPolicy.");

        var attempt = 0;

        while (true)
        {
            try
            {
                await next(context);
                return;
            }
            catch (Exception ex)
            {
                var retryContext = new RetryContext
                {
                    Attempt = attempt,
                    Exception = ex
                };

                // A message that cannot be deserialized fails the same way every time: do not retry it.
                if (ex is SerializationException || !retryPolicy.ShouldRetry(retryContext))
                    throw;

                await Task.Delay(retryPolicy.GetDelay(retryContext));
                attempt++;
            }
        }
    }
}

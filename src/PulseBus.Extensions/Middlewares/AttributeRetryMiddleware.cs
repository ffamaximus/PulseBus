using System;
using System.Threading.Tasks;
using PulseBus.Abstractions;
using PulseBus.Extensions.RetryPolicies;
using PulseBus.Pipeline;

namespace PulseBus.Extensions.Middlewares;

/// <summary>Fixed-delay retry. Obsolete: use RetryMiddleware with LinearRetryPolicy.</summary>
[Obsolete("Use RetryMiddleware + LinearRetryPolicy instead")]
public class AttributeRetryMiddleware : IMessageMiddleware
{
    private readonly RetryMiddleware _inner;

    /// <summary>Creates the middleware.</summary>
    /// <param name="attempts">Total executions, including the first one (same meaning as [Retry(attempts, delaySeconds)]).</param>
    /// <param name="delaySeconds">Seconds between executions.</param>
    public AttributeRetryMiddleware(int attempts, int delaySeconds)
    {
        _inner = new RetryMiddleware(LinearRetryPolicy.FromAttempts(attempts, delaySeconds));
    }

    /// <inheritdoc />
    public Task InvokeAsync(MiddlewareContext context, MiddlewareDelegate next)
        => _inner.InvokeAsync(context, next);
}

using System;
using PulseBus.Abstractions;
using PulseBus.Models;

namespace PulseBus.Extensions.RetryPolicies;

/// <summary>Retries with exponential delays: 1s, 2s, 4s, 8s...</summary>
public class ExponentialRetryPolicy : IMessageRetryPolicy
{
    /// <summary>Retries after the first execution.</summary>
    public int MaxRetries { get; }

    /// <summary>Creates the policy.</summary>
    /// <param name="maxRetries">Retries after the first execution.</param>
    public ExponentialRetryPolicy(int maxRetries = 5)
    {
        MaxRetries = maxRetries;
    }

    /// <inheritdoc />
    public bool ShouldRetry(RetryContext context)
        => context.Attempt < MaxRetries;

    /// <inheritdoc />
    public TimeSpan GetDelay(RetryContext context)
        => TimeSpan.FromSeconds(Math.Pow(2, context.Attempt));
}
#nullable enable
using System;
using PulseBus.Abstractions;
using PulseBus.Models;

namespace PulseBus.Extensions.RetryPolicies;

/// <summary>Fixed delay between retries.</summary>
/// <param name="maxRetries">Retries after the first execution (0 = no retry).</param>
/// <param name="delaySeconds">Delay between retries, in seconds.</param>
public class LinearRetryPolicy(int maxRetries, int delaySeconds) : IMessageRetryPolicy
{
    /// <summary>
    /// Builds the policy from total executions, the meaning used by <c>[Retry(attempts, delaySeconds)]</c>:
    /// <c>[Retry(3, 5)]</c> = 3 executions in total (1 + 2 retries).
    /// </summary>
    public static LinearRetryPolicy FromAttempts(int attempts, int delaySeconds)
        => new(Math.Max(0, attempts - 1), delaySeconds);

    /// <inheritdoc />
    public bool ShouldRetry(RetryContext context)
        => context.Attempt < maxRetries;

    /// <inheritdoc />
    public TimeSpan GetDelay(RetryContext context)
        => TimeSpan.FromSeconds(delaySeconds);
}

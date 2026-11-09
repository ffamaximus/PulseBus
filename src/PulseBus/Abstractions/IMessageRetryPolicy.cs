using System;
using PulseBus.Models;

namespace PulseBus.Abstractions;

/// <summary>Decides whether and when a failed message is retried.</summary>
public interface IMessageRetryPolicy
{
    /// <summary>Returns <c>true</c> to retry.</summary>
    /// <param name="context">Attempt number (0 = first retry) and exception.</param>
    bool ShouldRetry(RetryContext context);
    /// <summary>Delay before the next attempt.</summary>
    /// <param name="context">Attempt number (0 = first retry) and exception.</param>
    TimeSpan GetDelay(RetryContext context);
}
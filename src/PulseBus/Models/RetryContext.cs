using System;

namespace PulseBus.Models;

/// <summary>Information passed to <see cref="Abstractions.IMessageRetryPolicy"/>.</summary>
public class RetryContext
{
    /// <summary>Retry number, starting at 0 for the first retry.</summary>
    public int Attempt { get; set; }
    /// <summary>Exception of the failed attempt.</summary>
    public Exception Exception { get; set; }
}
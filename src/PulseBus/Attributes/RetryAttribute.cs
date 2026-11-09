using System;

namespace PulseBus.Attributes;

/// <summary>Retries the listener with a fixed delay. <c>[Retry(3, 5)]</c> = 3 executions in total, 5 seconds apart.</summary>
/// <param name="attempts">Total executions, including the first one.</param>
/// <param name="delaySeconds">Seconds between executions.</param>
[AttributeUsage(AttributeTargets.Class)]
public class RetryAttribute(int attempts, int delaySeconds) : Attribute
{
    /// <summary>Total executions, including the first one.</summary>
    public int Attempts { get; } = attempts;
    /// <summary>Seconds between executions.</summary>
    public int DelaySeconds { get; } = delaySeconds;
}

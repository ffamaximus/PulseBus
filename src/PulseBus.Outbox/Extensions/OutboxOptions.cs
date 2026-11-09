namespace PulseBus.Outbox.Extensions;

/// <summary>Outbox settings.</summary>
public class OutboxOptions
{
    /// <summary>Milliseconds between processing runs. Default: 500.</summary>
    public int ProcessingIntervalMs { get; set; } = 500;
    /// <summary>Messages published per run. Default: 50.</summary>
    public int MaxBatchSize { get; set; } = 50;
    /// <summary>Enables the outbox middleware. Default: true.</summary>
    public bool EnableMiddleware { get; set; } = true;
    /// <summary>Publish attempts per message. Default: 3.</summary>
    public int MaxRetries { get; set; } = 3;
    /// <summary>Milliseconds between publish attempts. Default: 1000.</summary>
    public int RetryBackoffMs { get; set; } = 1000;
}
using System;

namespace PulseBus.Attributes;

/// <summary>Sends messages that fail (after retries) to this dead-letter queue.</summary>
[AttributeUsage(AttributeTargets.Class)]
public class DeadLetterAttribute : Attribute
{
    /// <summary>Dead-letter queue name.</summary>
    public string QueueName { get; }
    /// <summary>Creates the attribute.</summary>
    /// <param name="queueName">Dead-letter queue name.</param>
    public DeadLetterAttribute(string queueName)
    {
        QueueName = queueName;
    }
}

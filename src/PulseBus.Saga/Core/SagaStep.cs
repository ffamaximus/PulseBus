namespace PulseBus.Saga.Core;

/// <summary>One step of a saga: the event that triggers it and what happens next.</summary>
/// <param name="eventType">Type of the event that triggers the step.</param>
public class SagaStep(Type eventType)
{
    /// <summary>Type of the event that triggers the step.</summary>
    public Type EventType { get; } = eventType;

    /// <summary>Command sent when the step runs (created with a <c>Guid sagaId</c> constructor), or <c>null</c>.</summary>
    public Type? CommandType { get; set; }

    /// <summary>Event expected after this step, or <c>null</c>.</summary>
    public Type? NextEventType { get; set; }

    /// <summary>True when this step completes the saga.</summary>
    public bool IsFinal { get; set; }
}

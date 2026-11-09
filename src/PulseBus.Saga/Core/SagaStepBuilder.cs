using PulseBus.Saga.Abstractions;

namespace PulseBus.Saga.Core;

/// <summary>Fluent configuration of a single <see cref="SagaStep"/>.</summary>
/// <typeparam name="TState">Type of the saga state.</typeparam>
/// <param name="step">The step being configured.</param>
public class SagaStepBuilder<TState>(SagaStep step)
    where TState : ISagaState
{
    /// <summary>Sends <typeparamref name="TCommand"/> when the step runs.</summary>
    /// <typeparam name="TCommand">Command type; needs a constructor that receives the saga id (<c>Guid</c>).</typeparam>
    public SagaStepBuilder<TState> Then<TCommand>()
    {
        step.CommandType = typeof(TCommand);
        return this;
    }

    /// <summary>Declares the event expected after this step.</summary>
    /// <typeparam name="TEvent">Type of the next event.</typeparam>
    public SagaStepBuilder<TState> On<TEvent>()
    {
        step.NextEventType = typeof(TEvent);
        return this;
    }

    /// <summary>Marks this step as the last one: the saga is completed when it runs.</summary>
    public void Complete()
    {
        step.IsFinal = true;
    }
}

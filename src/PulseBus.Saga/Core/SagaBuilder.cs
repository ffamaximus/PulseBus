using PulseBus.Saga.Abstractions;

namespace PulseBus.Saga.Core;

/// <summary>Fluent builder used by <see cref="SagaDefinition{TState}"/> to declare the saga steps.</summary>
/// <typeparam name="TState">Type of the saga state.</typeparam>
public class SagaBuilder<TState> : ISagaBuilder
    where TState : ISagaState
{
    private readonly List<SagaStep> _steps = new();

    /// <summary>Adds the first step: the event that starts (or continues) the saga.</summary>
    /// <typeparam name="TEvent">Type of the event that triggers the step.</typeparam>
    /// <returns>A builder to configure the step.</returns>
    public SagaStepBuilder<TState> StartWith<TEvent>()
    {
        var step = new SagaStep(typeof(TEvent));
        _steps.Add(step);
        return new SagaStepBuilder<TState>(step);
    }

    /// <inheritdoc />
    public void AddStep(SagaStep step)
    {
        _steps.Add(step);
    }

    /// <summary>Returns the declared steps, in order.</summary>
    public IReadOnlyList<SagaStep> Build() => _steps;
}

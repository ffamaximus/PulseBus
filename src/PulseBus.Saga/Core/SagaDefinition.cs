using PulseBus.Saga.Abstractions;

namespace PulseBus.Saga.Core;

/// <summary>
/// Base class to declare a saga: override <see cref="Configure"/> and describe its steps with
/// <see cref="StartWith{TEvent}"/>.
/// </summary>
/// <typeparam name="TState">Type of the state persisted for each saga instance.</typeparam>
public abstract class SagaDefinition<TState> : ISagaDefinition
    where TState : ISagaState, new()
{
    private readonly SagaBuilder<TState> _builder = new();

    /// <inheritdoc />
    public Type StateType => typeof(TState);

    /// <summary>Declares the saga steps. Called by <see cref="GetSteps"/>.</summary>
    public abstract void Configure();

    /// <inheritdoc />
    public IReadOnlyList<SagaStep> GetSteps()
    {
        Configure();
        return _builder.Build();
    }

    /// <summary>Starts the declaration of a step triggered by <typeparamref name="TEvent"/>.</summary>
    /// <typeparam name="TEvent">Type of the event that triggers the step.</typeparam>
    /// <returns>A builder to configure the step.</returns>
    protected SagaStepBuilder<TState> StartWith<TEvent>()
        => _builder.StartWith<TEvent>();
}

using PulseBus.Saga.Core;

namespace PulseBus.Saga.Abstractions;

/// <summary>Collects the steps that make up a saga definition.</summary>
public interface ISagaBuilder
{
    /// <summary>Adds a step to the saga.</summary>
    /// <param name="step">The step to add.</param>
    void AddStep(SagaStep step);
}

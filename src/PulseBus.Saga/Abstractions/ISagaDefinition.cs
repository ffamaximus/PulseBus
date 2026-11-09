using PulseBus.Saga.Core;

namespace PulseBus.Saga.Abstractions;

/// <summary>Describes a saga: the type of its state and the ordered steps it goes through.</summary>
public interface ISagaDefinition
{
    /// <summary>Type of the state persisted for each saga instance.</summary>
    Type StateType { get; }

    /// <summary>Returns the steps of the saga, in order.</summary>
    IReadOnlyList<SagaStep> GetSteps();
}

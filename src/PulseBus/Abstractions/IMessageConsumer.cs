using System.Threading;
using System.Threading.Tasks;

namespace PulseBus.Abstractions;

/// <summary>Receives messages from a queue/topic.</summary>
public interface IMessageConsumer
{
    /// <summary>Starts consuming.</summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    Task StartAsync(CancellationToken cancellationToken = default);
    /// <summary>Stops consuming.</summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    Task StopAsync(CancellationToken cancellationToken = default);
}
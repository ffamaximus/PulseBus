#nullable enable
using System;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using PulseBus.Abstractions;
using PulseBus.Diagnostics;
using PulseBus.Models;

namespace PulseBus.Pipeline;

/// <summary>
/// Runs a message through a pipeline the same way for every provider: one DI scope per message,
/// ambient <see cref="PulseBusContext"/> (correlation propagation) and a consumer trace span.
/// </summary>
public static class MessageDispatcher
{
    /// <summary>Runs a received message through the pipeline.</summary>
    /// <param name="rootServices">Root service provider (a scope is created per message), or <c>null</c>.</param>
    /// <param name="pipeline">The pipeline built with <see cref="MiddlewarePipeline.Build"/>.</param>
    /// <param name="envelope">The received message.</param>
    /// <param name="messageContext">Metadata and settlement of the message.</param>
    public static async Task DispatchAsync(
        IServiceProvider? rootServices,
        MiddlewareDelegate pipeline,
        MessageEnvelope envelope,
        IMessageContext messageContext)
    {
        using var activity = PulseBusDiagnostics.StartConsumeActivity(envelope);
        var previous = PulseBusContext.Current;
        PulseBusContext.Current = messageContext;

        try
        {
            if (rootServices is null)
            {
                await pipeline(new MiddlewareContext { Envelope = envelope, MessageContext = messageContext });
                return;
            }

            await using var scope = rootServices.CreateAsyncScope();
            await pipeline(new MiddlewareContext
            {
                Envelope = envelope,
                MessageContext = messageContext,
                Services = scope.ServiceProvider
            });
        }
        finally
        {
            PulseBusContext.Current = previous;
        }
    }
}

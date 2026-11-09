using System.Threading.Tasks;
using PulseBus.Pipeline;

namespace PulseBus.Abstractions;

/// <summary>Step of the message pipeline (logging, retry, idempotency...).</summary>
public interface IMessageMiddleware
{
    /// <summary>Runs the middleware.</summary>
    /// <param name="context">The message being processed.</param>
    /// <param name="next">The rest of the pipeline; call it to continue.</param>
    Task InvokeAsync(MiddlewareContext context, MiddlewareDelegate next);
}
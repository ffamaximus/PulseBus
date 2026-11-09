using System;
using System.Threading.Tasks;
using PulseBus.Abstractions;
using PulseBus.Exceptions;
using PulseBus.Pipeline;

namespace PulseBus.Listeners;

/// <summary>
/// Implements [Retry(attempts, delaySeconds)]: fixed delay, attempts = total executions.
/// A message that cannot be deserialized is not retried (it would fail the same way every time).
/// </summary>
internal sealed class ListenerRetryMiddleware(int attempts, int delaySeconds) : IMessageMiddleware
{
    public async Task InvokeAsync(MiddlewareContext context, MiddlewareDelegate next)
    {
        for (var execution = 1; ; execution++)
        {
            try
            {
                await next(context);
                return;
            }
            catch (Exception ex) when (execution < attempts && ex is not SerializationException)
            {
                await Task.Delay(TimeSpan.FromSeconds(delaySeconds));
            }
        }
    }
}

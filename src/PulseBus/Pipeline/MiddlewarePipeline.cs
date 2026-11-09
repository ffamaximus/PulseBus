using System.Collections.Generic;
using System.Linq;
using PulseBus.Abstractions;

namespace PulseBus.Pipeline;

/// <summary>Builds middleware pipelines.</summary>
public static class MiddlewarePipeline
{
    /// <summary>
    /// Chains the middlewares (first registered = outermost) around the terminal delegate.
    /// Build it once per subscription and reuse it for every message.
    /// </summary>
    public static MiddlewareDelegate Build(MiddlewareDelegate terminal, IEnumerable<IMessageMiddleware> middlewares)
    {
        var next = terminal;

        foreach (var middleware in middlewares.Reverse())
        {
            var current = next;
            next = ctx => middleware.InvokeAsync(ctx, current);
        }

        return next;
    }
}

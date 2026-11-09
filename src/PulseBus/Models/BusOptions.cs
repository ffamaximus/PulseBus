using System;
using System.Collections.Generic;
using PulseBus.Abstractions;
using PulseBus.Listeners;

namespace PulseBus.Models;

/// <summary>Options of the bus, filled by <see cref="Builders.PulseBusBuilder"/>.</summary>
public record BusOptions
{
    /// <summary>Provider set in code; a provider registered in DI takes precedence.</summary>
    public IBusProvider Provider { get; set; }
    /// <summary>Message serializer (default: JSON).</summary>
    public IMessageSerializer Serializer { get; set; }
    /// <summary>Global middlewares, in execution order (first = outermost).</summary>
    public IList<IMessageMiddleware> Middlewares { get; set; } = new List<IMessageMiddleware>();
    /// <summary>Policy used by RetryMiddleware when none is passed to it.</summary>
    public IMessageRetryPolicy RetryPolicy { get; set; }
    /// <summary>Store used by IdempotencyMiddleware when none is passed to it.</summary>
    public IIdempotencyStore IdempotencyStore { get; set; }

    /// <summary>
    /// Listener settings by listener class name (from PulseBus:Listeners or ConfigureListener&lt;T&gt;).
    /// Same for every provider; they win over the attributes on the listener class.
    /// </summary>
    public IDictionary<string, ListenerOptions> Listeners { get; set; } =
        new Dictionary<string, ListenerOptions>(StringComparer.OrdinalIgnoreCase);
}

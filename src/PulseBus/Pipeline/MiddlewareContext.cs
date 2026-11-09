using System;
using PulseBus.Abstractions;
using PulseBus.Models;

namespace PulseBus.Pipeline;

/// <summary>The message flowing through the middleware pipeline.</summary>
public class MiddlewareContext
{
    /// <summary>The received message.</summary>
    public MessageEnvelope Envelope { get; set; }
    /// <summary>Metadata and settlement of the message.</summary>
    public IMessageContext MessageContext { get; set; }
    /// <summary>Services of the DI scope created for this message.</summary>
    public IServiceProvider Services { get; set; }
}
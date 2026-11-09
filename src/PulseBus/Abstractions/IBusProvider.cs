using System;
using System.Threading.Tasks;
using PulseBus.Models;

namespace PulseBus.Abstractions;

/// <summary>Transport implemented by each provider (RabbitMQ, ...): creates producers and consumers.</summary>
public interface IBusProvider
{
    /// <summary>Returns a producer. Providers may return one shared, thread-safe instance.</summary>
    IMessageProducer CreateProducer();
    /// <summary>Creates a consumer for a queue/topic (not started).</summary>
    /// <param name="topic">Queue or topic name.</param>
    /// <param name="handler">Called for every received message.</param>
    IMessageConsumer CreateConsumer(string topic, Func<MessageEnvelope, IMessageContext, Task> handler);
}
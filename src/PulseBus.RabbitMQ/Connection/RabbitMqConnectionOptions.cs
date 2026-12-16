#nullable enable
namespace PulseBus.RabbitMQ.Connection;

/// <summary>
/// RabbitMQ settings. Can be set in code (UseRabbitMq(o => ...)) or bound from configuration
/// (AddPulseBus(configuration, bus => bus.UseRabbitMq()), section "PulseBus:RabbitMq").
/// </summary>
public class RabbitMqConnectionOptions
{
    /// <summary>Broker host name. Required.</summary>
    public string Host { get; set; } = "";
    /// <summary>Broker port. Default: 5672.</summary>
    public int Port { get; set; } = 5672;
    /// <summary>User name.</summary>
    public string Username { get; set; } = "";
    /// <summary>Password.</summary>
    public string Password { get; set; } = "";
    /// <summary>
    /// Virtual host to connect to. Default: "/". Use one vhost per application when several apps share a broker,
    /// so their queues, exchanges and permissions stay isolated.
    /// </summary>
    public string VirtualHost { get; set; } = "/";
    /// <summary>Connects with TLS. Default: false.</summary>
    public bool UseTls { get; set; } = false;

    /// <summary>
    /// Waits for the broker to confirm every publish. A message the broker cannot route
    /// (e.g. its queue does not exist) makes PublishAsync throw instead of being lost silently.
    /// Default: true.
    /// </summary>
    public bool PublisherConfirms { get; set; } = true;

    /// <summary>
    /// Maximum number of channels used concurrently for publishing (pooled and reused). Default: 8.
    /// </summary>
    public int MaxPublishChannels { get; set; } = 8;

    /// <summary>
    /// Optional exchange for publish/subscribe. When empty (default) messages go straight to the queue
    /// named after the topic (point-to-point, previous behaviour). When set, messages are published to
    /// this exchange with the topic as routing key and every listener queue is bound to it, so several
    /// services can receive the same event.
    /// </summary>
    public string? Exchange { get; set; }

    /// <summary>Exchange type used when <see cref="Exchange"/> is set. Default: "topic" (supports * and # patterns).</summary>
    public string ExchangeType { get; set; } = "topic";

    internal bool UsesExchange => !string.IsNullOrWhiteSpace(Exchange);
}

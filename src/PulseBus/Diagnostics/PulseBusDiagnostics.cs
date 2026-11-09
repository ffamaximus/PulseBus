#nullable enable
using System.Diagnostics;
using PulseBus.Models;

namespace PulseBus.Diagnostics;

/// <summary>
/// OpenTelemetry-friendly tracing. To export PulseBus spans add <c>.AddSource(PulseBusDiagnostics.SourceName)</c>
/// to your tracer. Without it, W3C trace context is still propagated through the message headers.
/// </summary>
public static class PulseBusDiagnostics
{
    /// <summary>ActivitySource name for tracing ("PulseBus").</summary>
    public const string SourceName = "PulseBus";
    /// <summary>W3C trace context header.</summary>
    public const string TraceParentHeader = "traceparent";
    /// <summary>W3C trace state header.</summary>
    public const string TraceStateHeader = "tracestate";

    /// <summary>ActivitySource used for publish and consume spans.</summary>
    public static readonly ActivitySource ActivitySource = new(SourceName);

    internal static Activity? StartPublishActivity(string topic)
        => ActivitySource.StartActivity($"{topic} publish", ActivityKind.Producer);

    internal static void InjectTraceContext(MessageHeaders headers)
    {
        var activity = Activity.Current;
        if (activity is null || activity.IdFormat != ActivityIdFormat.W3C) return;
        if (headers.ContainsKey(TraceParentHeader)) return;

        headers[TraceParentHeader] = activity.Id;
        if (!string.IsNullOrEmpty(activity.TraceStateString))
            headers[TraceStateHeader] = activity.TraceStateString;
    }

    internal static Activity? StartConsumeActivity(MessageEnvelope envelope)
    {
        var traceParent = envelope.Headers.GetString(TraceParentHeader);
        var traceState = envelope.Headers.GetString(TraceStateHeader);

        var activity = traceParent is not null && ActivityContext.TryParse(traceParent, traceState, out var parent)
            ? ActivitySource.StartActivity($"{envelope.Topic} process", ActivityKind.Consumer, parent)
            : ActivitySource.StartActivity($"{envelope.Topic} process", ActivityKind.Consumer);

        activity?.SetTag("messaging.message.id", envelope.MessageId);
        activity?.SetTag("messaging.message.conversation_id", envelope.CorrelationId);
        activity?.SetTag("messaging.destination.name", envelope.Topic);
        return activity;
    }
}

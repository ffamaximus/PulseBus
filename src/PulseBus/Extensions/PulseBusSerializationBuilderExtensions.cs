using System;
using System.Text.Json;
using PulseBus.Abstractions;
using PulseBus.Builders;
using PulseBus.Serialization;

namespace PulseBus.Extensions;

/// <summary>Serializer selection — same for every provider. JSON (System.Text.Json) is used when nothing is set.</summary>
public static class PulseBusSerializationBuilderExtensions
{
    /// <summary>Uses a custom serializer (MessagePack, Protobuf, Newtonsoft...): implement IMessageSerializer.</summary>
    public static PulseBusBuilder UseSerializer(this PulseBusBuilder builder, IMessageSerializer serializer)
    {
        builder.Options.Serializer = serializer ?? throw new ArgumentNullException(nameof(serializer));
        return builder;
    }

    /// <summary>Uses the default JSON serializer with custom System.Text.Json options (naming policy, converters...).</summary>
    public static PulseBusBuilder ConfigureJson(this PulseBusBuilder builder, Action<JsonSerializerOptions> configure)
    {
        var options = JsonMessageSerializer.CreateDefaultOptions();
        configure(options);
        builder.Options.Serializer = new JsonMessageSerializer(options);
        return builder;
    }
}

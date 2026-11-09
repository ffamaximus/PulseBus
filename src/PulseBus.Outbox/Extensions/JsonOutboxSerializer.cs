using System.Text.Json;
using System.Text.Json.Serialization;
using PulseBus.Outbox.Abstractions;

namespace PulseBus.Outbox.Extensions;

/// <summary>JSON (System.Text.Json, camelCase) implementation of <see cref="IOutboxSerializer"/>.</summary>
public class JsonOutboxSerializer : IOutboxSerializer
{
    private static readonly JsonSerializerOptions Options = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = false,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        Converters =
        {
            new JsonStringEnumConverter()
        }
    };

    /// <inheritdoc />
    public string Serialize(object evt)
    {
        return JsonSerializer.Serialize(evt, Options);
    }

    /// <inheritdoc />
    public object Deserialize(string payload, string type)
    {
        var targetType = Type.GetType(type, throwOnError: true)!;
        return JsonSerializer.Deserialize(payload, targetType, Options)!;
    }
}

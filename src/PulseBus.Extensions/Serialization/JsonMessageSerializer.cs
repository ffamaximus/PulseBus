using System.Text.Json;

namespace PulseBus.Extensions.Serialization;

/// <summary>Kept for compatibility: same as the core <see cref="PulseBus.Serialization.JsonMessageSerializer"/>.</summary>
public class JsonMessageSerializer : PulseBus.Serialization.JsonMessageSerializer
{
    /// <summary>Creates the serializer with the default options.</summary>
    public JsonMessageSerializer()
    {
    }

    /// <summary>Creates the serializer.</summary>
    /// <param name="options">System.Text.Json options.</param>
    public JsonMessageSerializer(JsonSerializerOptions options) : base(options)
    {
    }
}

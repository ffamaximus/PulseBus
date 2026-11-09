#nullable enable
using System;
using System.Text.Json;
using PulseBus.Abstractions;
using PulseBus.Exceptions;

namespace PulseBus.Serialization;

/// <summary>
/// Default serializer (System.Text.Json), used when no other serializer is configured.
/// Writes property names as declared (PascalCase, same as previous versions) and reads them
/// case-insensitively, so messages from camelCase producers (e.g. the npm port) are understood too.
/// </summary>
public class JsonMessageSerializer : IMessageSerializer
{
    /// <summary>Default options: names as declared, case-insensitive reading.</summary>
    public static JsonSerializerOptions CreateDefaultOptions() => new(JsonSerializerDefaults.General)
    {
        PropertyNameCaseInsensitive = true
    };

    private readonly JsonSerializerOptions _options;

    /// <summary>Creates the serializer with the default options.</summary>
    public JsonMessageSerializer() : this(null)
    {
    }

    /// <summary>Creates the serializer.</summary>
    /// <param name="options">System.Text.Json options; <c>null</c> uses <see cref="CreateDefaultOptions"/>.</param>
    public JsonMessageSerializer(JsonSerializerOptions? options)
    {
        _options = options ?? CreateDefaultOptions();
    }

    /// <summary>Options in use.</summary>
    public JsonSerializerOptions Options => _options;

    /// <inheritdoc />
    public byte[] Serialize<T>(T message)
    {
        try
        {
            return JsonSerializer.SerializeToUtf8Bytes(message, _options);
        }
        catch (Exception ex) when (ex is JsonException or NotSupportedException)
        {
            throw new SerializationException(
                $"Could not serialize {typeof(T).Name} to JSON: {ex.Message}", nameof(JsonMessageSerializer), ex);
        }
    }

    /// <inheritdoc />
    public T Deserialize<T>(byte[] data)
    {
        try
        {
            return JsonSerializer.Deserialize<T>(data, _options)!;
        }
        catch (Exception ex) when (ex is JsonException or NotSupportedException)
        {
            throw new SerializationException(
                $"Could not deserialize the message as {typeof(T).Name}: {ex.Message}", nameof(JsonMessageSerializer), ex);
        }
    }
}

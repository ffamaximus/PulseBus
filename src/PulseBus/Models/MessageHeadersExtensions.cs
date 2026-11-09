#nullable enable
using System.Text;

namespace PulseBus.Models;

/// <summary>Helpers to read <see cref="MessageHeaders"/>.</summary>
public static class MessageHeadersExtensions
{
    /// <summary>
    /// Reads a header as text. Brokers such as RabbitMQ deliver string headers as UTF-8 byte arrays;
    /// this handles both representations.
    /// </summary>
    public static string? GetString(this MessageHeaders headers, string key)
        => headers.TryGetValue(key, out var value)
            ? value switch
            {
                null => null,
                string s => s,
                byte[] bytes => Encoding.UTF8.GetString(bytes),
                _ => value.ToString()
            }
            : null;
}

namespace PulseBus.Abstractions;

/// <summary>Converts messages to and from bytes. Default: JSON (System.Text.Json).</summary>
public interface IMessageSerializer
{
    /// <summary>Serializes a message.</summary>
    /// <typeparam name="T">Message type.</typeparam>
    /// <param name="message">The message.</param>
    byte[] Serialize<T>(T message);
    /// <summary>Deserializes a message.</summary>
    /// <typeparam name="T">Message type.</typeparam>
    /// <param name="data">Message bytes.</param>
    T Deserialize<T>(byte[] data);
}
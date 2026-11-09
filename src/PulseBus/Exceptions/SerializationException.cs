using System;

namespace PulseBus.Exceptions;

/// <summary>A message could not be serialized or deserialized. Not retried.</summary>
public class SerializationException : Exception
{
    /// <summary>Serializer that failed.</summary>
    public string SerializerType { get; }

    /// <summary>Creates the exception.</summary>
    /// <param name="message">Error message.</param>
    /// <param name="serializerType">Serializer that failed.</param>
    /// <param name="innerException">Original exception, if any.</param>
    public SerializationException(string message, string serializerType, Exception innerException = null)
        : base(message, innerException)
    {
        SerializerType = serializerType;
    }
}
using System;

namespace PulseBus.Exceptions;

/// <summary>Error reported by a transport provider (e.g. a message the broker could not route).</summary>
public class ProviderException : Exception
{
    /// <summary>Provider that raised the error (e.g. "RabbitMQ").</summary>
    public string ProviderName { get; }

    /// <summary>Creates the exception.</summary>
    /// <param name="message">Error message.</param>
    /// <param name="providerName">Provider that raised the error.</param>
    /// <param name="innerException">Original exception, if any.</param>
    public ProviderException(string message, string providerName, Exception innerException = null)
        : base(message, innerException)
    {
        ProviderName = providerName;
    }

}
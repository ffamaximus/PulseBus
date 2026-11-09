using System;

namespace PulseBus.Exceptions;

/// <summary>Configuration or runtime error of PulseBus.</summary>
public class PulseBusException : Exception
{
    /// <summary>Creates the exception.</summary>
    public PulseBusException()
    {
    }

    /// <summary>Creates the exception.</summary>
    /// <param name="message">Error message.</param>
    public PulseBusException(string message) : base(message)
    {
    }

    /// <summary>Creates the exception.</summary>
    /// <param name="message">Error message.</param>
    /// <param name="innerException">Original exception.</param>
    public PulseBusException(string message, Exception innerException) : base(message, innerException)
    {
    }
}
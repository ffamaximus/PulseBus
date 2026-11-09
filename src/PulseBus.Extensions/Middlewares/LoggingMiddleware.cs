#nullable enable
using System;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using PulseBus.Abstractions;
using PulseBus.Pipeline;

namespace PulseBus.Extensions.Middlewares;

/// <summary>Logs the start and the end of every processed message.</summary>
public class LoggingMiddleware : IMessageMiddleware
{
    private readonly ILogger? _logger;

    /// <summary>The logger is resolved from the message scope; without AddLogging() nothing is logged (no failure).</summary>
    public LoggingMiddleware()
    {
    }

    /// <summary>Creates the middleware with an explicit logger.</summary>
    /// <param name="logger">Logger to use.</param>
    public LoggingMiddleware(ILogger<LoggingMiddleware> logger)
    {
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task InvokeAsync(MiddlewareContext context, MiddlewareDelegate next)
    {
        var logger = _logger
                     ?? context.Services?.GetService<ILogger<LoggingMiddleware>>()
                     ?? (ILogger)NullLogger.Instance;

        logger.LogInformation("Processing message {MessageId} on topic {Topic}",
            context.Envelope.MessageId, context.Envelope.Topic);

        await next(context);

        logger.LogInformation("Message {MessageId} processed successfully",
            context.Envelope.MessageId);
    }
}

using System.Threading.Tasks;

namespace PulseBus.Pipeline;

/// <summary>The rest of the pipeline, as seen by a middleware.</summary>
/// <param name="context">The message being processed.</param>
public delegate Task MiddlewareDelegate(MiddlewareContext context);
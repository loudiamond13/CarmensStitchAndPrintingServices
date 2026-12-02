namespace Csps.Server.Http;

/// <summary>
/// Turns a request the client cancelled into a quiet 499, so the request log writes it at Information and not as a 500
/// Error (14 D-65, CWE-778). Only a cancellation while <see cref="HttpContext.RequestAborted"/> is cancelled is caught;
/// every other exception, and a cancellation the client did not cause, passes through to the generic 500.
/// </summary>
/// <param name="next">The next middleware.</param>
public sealed class ClientClosedRequestMiddleware(RequestDelegate next)
{
    /// <summary>Runs the rest of the pipeline and answers 499 when the client cancelled it.</summary>
    /// <param name="context">The current HTTP context.</param>
    /// <returns>A task that completes when the rest of the pipeline has run.</returns>
    public async Task InvokeAsync(HttpContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        try
        {
            await next(context).ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (context.RequestAborted.IsCancellationRequested)
        {
            if (!context.Response.HasStarted)
            {
                context.Response.StatusCode = StatusCodes.Status499ClientClosedRequest;
            }
        }
    }
}

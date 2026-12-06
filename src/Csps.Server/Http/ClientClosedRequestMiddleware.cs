namespace Csps.Server.Http;

/// <summary>
/// Turns a request the client cancelled into a quiet 499, so the request log writes it at Information and not as a 500
/// Error (14 D-65, CWE-778). Only a cancellation while <see cref="HttpContext.RequestAborted"/> is cancelled is caught;
/// every other exception, a server timeout, and a cancellation the client did not cause pass through to the generic 500.
/// A caught cancel that did not come from the client's own token, or that cut a started response short, is logged at
/// Information with the path only (review WR-04).
/// </summary>
/// <param name="next">The next middleware.</param>
/// <param name="logger">Writes the note for a cancel that is not the client's alone.</param>
public sealed partial class ClientClosedRequestMiddleware(RequestDelegate next, ILogger<ClientClosedRequestMiddleware> logger)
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
        catch (OperationCanceledException exception) when (context.RequestAborted.IsCancellationRequested && !IsTimeout(exception))
        {
            // Path only: the query string may carry values that must not reach the log.
            var path = context.Request.Path.Value ?? string.Empty;
            var type = exception.GetType().Name;
            if (context.Response.HasStarted)
            {
                LogCutShort(path, type);
                return;
            }

            context.Response.StatusCode = StatusCodes.Status499ClientClosedRequest;
            if (exception.CancellationToken == context.RequestAborted)
            {
                LogClientCancel(path);
            }
            else
            {
                LogOtherCancel(path, type);
            }
        }
    }

    // An outbound timeout (HttpClient, resilience) is a server fault even when the client also left.
    private static bool IsTimeout(Exception exception)
    {
        for (var current = exception.InnerException; current is not null; current = current.InnerException)
        {
            if (current is TimeoutException)
            {
                return true;
            }
        }

        return false;
    }

    [LoggerMessage(Level = LogLevel.Debug, Message = "The client cancelled the request to {Path}, so it ends as 499")]
    private partial void LogClientCancel(string path);

    [LoggerMessage(Level = LogLevel.Information, Message = "The client left the request to {Path}, and a cancel not from the client's own token ({ExceptionType}) ended it as 499")]
    private partial void LogOtherCancel(string path, string exceptionType);

    [LoggerMessage(Level = LogLevel.Information, Message = "The response to {Path} was cut short by a cancel ({ExceptionType}) after it had started, so its status could not change")]
    private partial void LogCutShort(string path, string exceptionType);
}

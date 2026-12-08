using Csps.Server.Http;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Testing;

namespace Csps.Server.IntegrationTests.Http;

/// <summary>
/// Review WR-04 (14 D-65): a cancel caused only by the client answers a quiet 499, any other cancel is logged at Information
/// with the path only, a server timeout still reaches the generic 500, and a started response keeps its status.
/// </summary>
public sealed class ClientClosedRequestMiddlewareTests
{
    private const string Path = "/api/v1/staff";

    private const string Query = "?token=fake-test-value";

    [Fact]
    public async Task AClientOnlyCancelAnswers499AndLogsBelowInformation()
    {
        using var aborted = Aborted();
        var context = Context(aborted.Token);
        var logger = new FakeLogger<ClientClosedRequestMiddleware>();
        var middleware = new ClientClosedRequestMiddleware(_ => throw new OperationCanceledException(aborted.Token), logger);

        await middleware.InvokeAsync(context);

        context.Response.StatusCode.ShouldBe(StatusCodes.Status499ClientClosedRequest);
        logger.Collector.GetSnapshot().Where(static record => record.Level >= LogLevel.Information).ShouldBeEmpty();
    }

    [Fact]
    public async Task ACancelFromAnotherTokenAnswers499AndLogsThePathAtInformation()
    {
        using var aborted = Aborted();
        using var other = Aborted();
        var context = Context(aborted.Token);
        var logger = new FakeLogger<ClientClosedRequestMiddleware>();
        var middleware = new ClientClosedRequestMiddleware(_ => throw new OperationCanceledException(other.Token), logger);

        await middleware.InvokeAsync(context);

        context.Response.StatusCode.ShouldBe(StatusCodes.Status499ClientClosedRequest);
        var record = logger.Collector.GetSnapshot().ShouldHaveSingleItem();
        record.Level.ShouldBe(LogLevel.Information);
        record.Message.ShouldContain(Path);
        record.Message.ShouldNotContain(Query);
        record.Exception.ShouldBeNull("only the path and the exception type are logged");
    }

    [Fact]
    public async Task AServerTimeoutIsNotTurnedInto499()
    {
        using var aborted = Aborted();
        var context = Context(aborted.Token);
        var logger = new FakeLogger<ClientClosedRequestMiddleware>();
        var middleware = new ClientClosedRequestMiddleware(
            _ => throw new TaskCanceledException("The outbound call timed out.", new TimeoutException()),
            logger);

        await Should.ThrowAsync<TaskCanceledException>(() => middleware.InvokeAsync(context));

        context.Response.StatusCode.ShouldBe(StatusCodes.Status200OK);
    }

    [Fact]
    public async Task AStartedResponseKeepsItsStatusAndIsLoggedAsCutShort()
    {
        using var aborted = Aborted();
        var context = Context(aborted.Token);
        context.Features.Set<IHttpResponseFeature>(new StartedResponseFeature());
        var logger = new FakeLogger<ClientClosedRequestMiddleware>();
        var middleware = new ClientClosedRequestMiddleware(_ => throw new OperationCanceledException(aborted.Token), logger);

        await Should.NotThrowAsync(() => middleware.InvokeAsync(context));

        context.Response.StatusCode.ShouldBe(StatusCodes.Status200OK);
        var record = logger.Collector.GetSnapshot().ShouldHaveSingleItem();
        record.Level.ShouldBe(LogLevel.Information);
        record.Message.ShouldContain(Path);
        record.Message.ShouldContain("cut short");
        logger.Collector.GetSnapshot().ShouldNotContain(static item => item.Level >= LogLevel.Warning);
    }

    private static CancellationTokenSource Aborted()
    {
        var source = new CancellationTokenSource();
        source.Cancel();
        return source;
    }

    private static DefaultHttpContext Context(CancellationToken aborted)
    {
        var context = new DefaultHttpContext { RequestAborted = aborted };
        context.Request.Path = Path;
        context.Request.QueryString = new QueryString(Query);
        return context;
    }

    private sealed class StartedResponseFeature : HttpResponseFeature
    {
        public override bool HasStarted => true;
    }
}

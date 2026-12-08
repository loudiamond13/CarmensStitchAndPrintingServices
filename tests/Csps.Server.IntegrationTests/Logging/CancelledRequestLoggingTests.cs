using System.Globalization;
using System.Net;
using Csps.Application.Ports;
using Csps.Application.Security;
using Csps.Application.Staff;
using Csps.Server.IntegrationTests.Http;
using Csps.Testing;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Serilog.Events;

namespace Csps.Server.IntegrationTests.Logging;

/// <summary>
/// 14 D-65 (R-17, SEC-05, CWE-778): a request the client cancels logs once as a 499 at Information and writes no Error,
/// while a cancellation the client did not cause still answers the generic 500 and logs as an Error.
/// </summary>
public sealed class CancelledRequestLoggingTests(CspsDatabase database) : IClassFixture<CspsDatabase>
{
    private const string Route = "/api/v1/staff";

    private static readonly TimeSpan Wait = TimeSpan.FromSeconds(30);

    [Fact]
    public async Task AClientCancelledCallLogsOnceAs499AtInformationAndWritesNoError()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        await using var baseFactory = CspsApiFactory.ForDatabase(database.ConnectionString);
        var probe = new Probe(throwOnItsOwn: false);
        await using var factory = WithProbe(baseFactory, probe);
        var caller = await TestSessions.StartAsync(factory, Roles.Manager);
        using var client = factory.CreateClient();
        using var cancel = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        using var request = ApiRequests.Get(Route, caller.AccessToken);

        var call = client.SendAsync(request, cancel.Token);
        await probe.Entered.Task.WaitAsync(Wait, cancellationToken);
        await cancel.CancelAsync();
        await Should.ThrowAsync<OperationCanceledException>(call);
        await probe.Finished.Task.WaitAsync(Wait, cancellationToken);

        var logEvent = await LogEvents.RequestCompletionAsync(baseFactory.Sink, Route, cancellationToken);
        Convert.ToInt32(LogEvents.Scalar(logEvent, "StatusCode"), CultureInfo.InvariantCulture).ShouldBe(499);
        logEvent.Level.ShouldBe(LogEventLevel.Information);
        baseFactory.Sink.Events.Where(static e => e.Level >= LogEventLevel.Error)
            .Select(static e => $"{e.Level}: {e.MessageTemplate.Text} {e.Exception?.GetType().Name}")
            .ShouldBeEmpty("a client cancel must not write an Error event");
    }

    [Fact]
    public async Task ACancellationTheClientDidNotCauseStillAnswersTheGeneric500AndLogsAnError()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        await using var baseFactory = CspsApiFactory.ForDatabase(database.ConnectionString);
        var probe = new Probe(throwOnItsOwn: true);
        await using var factory = WithProbe(baseFactory, probe);
        var caller = await TestSessions.StartAsync(factory, Roles.Manager);
        using var client = factory.CreateClient();
        using var request = ApiRequests.Get(Route, caller.AccessToken);

        using var response = await client.SendAsync(request, cancellationToken);

        response.StatusCode.ShouldBe(HttpStatusCode.InternalServerError);
        var problem = await ProblemJson.ReadAsync(response, cancellationToken);
        problem.GetProperty("detail").GetString().ShouldNotBeNull().ShouldStartWith("Something went wrong. Reference:");
        await probe.Finished.Task.WaitAsync(Wait, cancellationToken);
        var logEvent = await LogEvents.RequestCompletionAsync(baseFactory.Sink, Route, cancellationToken);
        Convert.ToInt32(LogEvents.Scalar(logEvent, "StatusCode"), CultureInfo.InvariantCulture).ShouldBe(500);
        logEvent.Level.ShouldBe(LogEventLevel.Error);
    }

    [Fact]
    public async Task ANormalCallAnswers200AndLogsAtInformation()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        await using var factory = CspsApiFactory.ForDatabase(database.ConnectionString);
        var caller = await TestSessions.StartAsync(factory, Roles.Manager);
        using var client = factory.CreateClient();
        using var request = ApiRequests.Get(Route, caller.AccessToken);

        using var response = await client.SendAsync(request, cancellationToken);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var logEvent = await LogEvents.RequestCompletionAsync(factory.Sink, Route, cancellationToken);
        Convert.ToInt32(LogEvents.Scalar(logEvent, "StatusCode"), CultureInfo.InvariantCulture).ShouldBe(200);
        logEvent.Level.ShouldBe(LogEventLevel.Information);
    }

    // Swaps the staff list for the probe's double and signals when the whole pipeline has finished the staff request.
    private static WebApplicationFactory<Program> WithProbe(CspsApiFactory factory, Probe probe) =>
        factory.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
        {
            var real = services.Last(static descriptor => descriptor.ServiceType == typeof(IStaffDirectory));
            var realType = real.ImplementationType ?? throw new InvalidOperationException("The staff directory is not registered by type.");
            services.Remove(real);
            services.AddScoped<IStaffDirectory>(provider =>
                new StallingStaffDirectory((IStaffDirectory)ActivatorUtilities.CreateInstance(provider, realType), probe));
            services.AddTransient<IStartupFilter>(_ => new FinishedFilter(probe));
        }));

    private sealed class Probe(bool throwOnItsOwn)
    {
        public bool ThrowOnItsOwn { get; } = throwOnItsOwn;

        public TaskCompletionSource Entered { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public TaskCompletionSource Finished { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
    }

    // The list read either waits until its token is cancelled or throws a cancellation on its own.
    private sealed class StallingStaffDirectory(IStaffDirectory inner, Probe probe) : IStaffDirectory
    {
        public async Task<IReadOnlyList<StaffMember>> ListActiveStaffAsync(CancellationToken cancellationToken)
        {
            probe.Entered.TrySetResult();
            if (probe.ThrowOnItsOwn)
            {
                throw new OperationCanceledException("Cancelled by the server, not the client.");
            }

            await Task.Delay(Timeout.Infinite, cancellationToken).ConfigureAwait(false);
            throw new InvalidOperationException("The wait ended without a cancellation.");
        }

        public Task<StaffState?> GetStaffStateAsync(Guid id, CancellationToken cancellationToken) =>
            inner.GetStaffStateAsync(id, cancellationToken);
    }

    // Outermost middleware: marks the staff request finished after every other middleware, the exception handler included.
    private sealed class FinishedFilter(Probe probe) : IStartupFilter
    {
        public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next) => app =>
        {
            app.Use(async (context, nextMiddleware) =>
            {
                try
                {
                    await nextMiddleware(context).ConfigureAwait(false);
                }
                finally
                {
                    if (context.Request.Path.StartsWithSegments(Route, StringComparison.Ordinal))
                    {
                        probe.Finished.TrySetResult();
                    }
                }
            });
            next(app);
        };
    }
}

using System.Data;
using System.Globalization;
using Csps.LegacyFitCheck.Findings;
using Csps.LegacyFitCheck.Source;
using Microsoft.EntityFrameworkCore;

namespace Csps.LegacyFitCheck.Discovery;

/// <summary>
/// The review verb: reads the legacy restore and the private live copy, read-only, and writes a counts-only summary under _local. Both
/// targets are checked before any read. The console gets counts and a relative path only, and a failure names the exception type only,
/// because console text can reach logs and transcripts.
/// </summary>
internal static class ReviewRunner
{
    public static async Task<int> RunAsync(
        DiscoveryTargets targets,
        string localRoot,
        TimeProvider time,
        TextWriter output,
        TextWriter error,
        CancellationToken cancellationToken,
        FitCheckHooks? hooks = null)
    {
        ArgumentNullException.ThrowIfNull(targets);
        ArgumentNullException.ThrowIfNull(time);
        ArgumentNullException.ThrowIfNull(output);
        ArgumentNullException.ThrowIfNull(error);

        var restoreCheck = LegacySource.Check(targets.LegacyConnectionString);
        if (!restoreCheck.Allowed)
        {
            await error.WriteLineAsync($"Refused: {restoreCheck.Reason}").ConfigureAwait(false);
            return Program.Refused;
        }

        var liveCheck = LiveCopySource.Check(targets.LiveCopyConnectionString);
        if (!liveCheck.Allowed)
        {
            await error.WriteLineAsync($"Refused: {liveCheck.Reason}").ConfigureAwait(false);
            return Program.Refused;
        }

        try
        {
            var read = await ReadAsync(
                LegacySource.Prepare(targets.LegacyConnectionString),
                LiveCopySource.Prepare(targets.LiveCopyConnectionString),
                hooks,
                cancellationToken).ConfigureAwait(false);
            if (WriteEvidence.Compare(read.Before, read.After) == WriteEvidenceVerdict.Changed)
            {
                await error.WriteLineAsync("Failed: the restore changed during the run.").ConfigureAwait(false);
                return Program.Failed;
            }

            var rendered = ReviewRenderer.RenderSummary(read.Summary, time.GetLocalNow());
            if (PrivacySelfCheck.Check(rendered, read.ReadValues, []) != PrivacyVerdict.Clean)
            {
                await error.WriteLineAsync("Failed: the summary held a personal value, so it was not written.").ConfigureAwait(false);
                return Program.Failed;
            }

            var path = await FindingsWriter.WriteDiscoveryFileAsync(localRoot, "review-summary", rendered, time, cancellationToken).ConfigureAwait(false);
            await output.WriteLineAsync($"Review summary (counts only): {path}").ConfigureAwait(false);
            await output.WriteLineAsync(string.Create(CultureInfo.InvariantCulture, $"Legacy users: {read.Summary.LegacyUsers}")).ConfigureAwait(false);
            await output.WriteLineAsync(string.Create(CultureInfo.InvariantCulture, $"CSPS staff on the live copy: {read.Summary.LiveStaff}")).ConfigureAwait(false);
            return Program.Succeeded;
        }
        catch (Exception exception)
        {
            await error.WriteLineAsync($"Failed: {exception.GetType().Name}").ConfigureAwait(false);
            return Program.Failed;
        }
    }

    private static async Task<ReviewRead> ReadAsync(string legacyConnectionString, string liveConnectionString, FitCheckHooks? hooks, CancellationToken cancellationToken)
    {
        var source = DiscoveryDbContext.Open(legacyConnectionString);
        await using (source.ConfigureAwait(false))
        {
            // One transaction around each copy's read window, never committed: disposal rolls it back.
            var transaction = await source.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted, cancellationToken).ConfigureAwait(false);
            await using (transaction.ConfigureAwait(false))
            {
                var before = await WriteEvidence.CaptureAsync(source, cancellationToken).ConfigureAwait(false);
                var legacyUsers = await source.AspNetUsers.CountAsync(cancellationToken).ConfigureAwait(false);
                var legacyNames = await source.AspNetUsers
                    .Select(static user => new { user.UserName, user.Email, user.FirstName, user.LastName })
                    .ToListAsync(cancellationToken)
                    .ConfigureAwait(false);

                var live = LiveCopyReader.Open(liveConnectionString);
                await using (live.ConfigureAwait(false))
                {
                    var liveTransaction = await live.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted, cancellationToken).ConfigureAwait(false);
                    await using (liveTransaction.ConfigureAwait(false))
                    {
                        var staff = await LiveCopyReader.ReadStaffAsync(live, cancellationToken).ConfigureAwait(false);
                        var listFacts = await LiveCopyReader.ReadListFactsAsync(live, cancellationToken).ConfigureAwait(false);

                        if (hooks?.BetweenEvidence is { } between)
                        {
                            await between(cancellationToken).ConfigureAwait(false);
                        }

                        var after = await WriteEvidence.CaptureAsync(source, cancellationToken).ConfigureAwait(false);
                        List<string?> values = [.. legacyNames.SelectMany(static user => new[] { user.UserName, user.Email, user.FirstName, user.LastName })];
                        values.AddRange(staff.SelectMany(static person => new[] { person.Email, person.FirstName, person.LastName }));
                        return new ReviewRead(new ReviewSummary(legacyUsers, staff.Count, listFacts), values, before, after);
                    }
                }
            }
        }
    }

    private sealed record ReviewRead(ReviewSummary Summary, IReadOnlyList<string?> ReadValues, WriteEvidenceSnapshot Before, WriteEvidenceSnapshot After);
}

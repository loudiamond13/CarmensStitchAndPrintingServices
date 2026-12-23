using System.Data;
using System.Globalization;
using Csps.Legacy.Shared.Source;
using Csps.LegacyFitCheck.Findings;
using Csps.LegacyFitCheck.Source;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace Csps.LegacyFitCheck.Discovery;

/// <summary>
/// The discovery verbs. <c>schema</c> reads the catalog of the legacy restore and writes a counts-only facts file under _local.
/// The console gets counts and a relative path only, and a failure names the exception type only, because console text can reach
/// logs and transcripts.
/// </summary>
internal static class DiscoveryRunner
{
    public static async Task<int> SchemaAsync(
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

        var check = LegacySource.Check(targets.LegacyConnectionString);
        if (!check.Allowed)
        {
            await error.WriteLineAsync($"Refused: {check.Reason}").ConfigureAwait(false);
            return Program.Refused;
        }

        try
        {
            var databaseName = new SqlConnectionStringBuilder(targets.LegacyConnectionString).InitialCatalog;
            var read = await ReadAsync(LegacySource.Prepare(targets.LegacyConnectionString), databaseName, hooks, cancellationToken).ConfigureAwait(false);
            if (WriteEvidence.Compare(read.Before, read.After) == WriteEvidenceVerdict.Changed)
            {
                await error.WriteLineAsync("Failed: the restore changed during the run.").ConfigureAwait(false);
                return Program.Failed;
            }

            var rendered = SchemaFactsRenderer.Render(read.Facts, time.GetLocalNow(), read.Coverage, read.Constraints, read.Profile.Shapes, read.People, read.Anomalies, read.Images);
            var allowedWords = read.Facts.Tables.Select(static table => table.Name)
                .Concat(read.Profile.Shapes.Select(static shape => shape.Column))
                .Concat(read.People.Accounts.PerRole.Select(static role => role.Role))
                .Concat(SchemaFactsRenderer.Vocabulary);
            var privacy = PrivacySelfCheck.Examine(rendered, read.Profile.TextValues.Concat(read.People.ReadValues).Concat(read.ImageValues), allowedWords);
            if (privacy.Verdict != PrivacyVerdict.Clean)
            {
                await error.WriteLineAsync($"Failed: the facts held a personal value in section '{privacy.Section}', so they were not written.").ConfigureAwait(false);
                return Program.Failed;
            }

            var path = await FindingsWriter.WriteDiscoveryFileAsync(localRoot, "schema-facts", rendered, time, cancellationToken).ConfigureAwait(false);
            await output.WriteLineAsync($"Schema facts (counts only): {path}").ConfigureAwait(false);
            await output.WriteLineAsync(string.Create(CultureInfo.InvariantCulture, $"Tables: {read.Facts.Tables.Count}")).ConfigureAwait(false);
            return Program.Succeeded;
        }
        catch (Exception exception)
        {
            await error.WriteLineAsync($"Failed: {exception.GetType().Name}").ConfigureAwait(false);
            return Program.Failed;
        }
    }

    private static async Task<SchemaRead> ReadAsync(string connectionString, string databaseName, FitCheckHooks? hooks, CancellationToken cancellationToken)
    {
        var source = DiscoveryDbContext.Open(connectionString);
        await using (source.ConfigureAwait(false))
        {
            // One transaction around the whole read window, never committed: disposal rolls it back. It also keeps one connection
            // open, because a database with auto-close resets its index usage counters when the last connection closes.
            var transaction = await source.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted, cancellationToken).ConfigureAwait(false);
            await using (transaction.ConfigureAwait(false))
            {
                var before = await WriteEvidence.CaptureAsync(source, cancellationToken).ConfigureAwait(false);
                var facts = await SchemaCatalog.ReadAsync(source, databaseName, cancellationToken).ConfigureAwait(false);
                var constraints = await ConstraintCatalog.ReadAsync(source, cancellationToken).ConfigureAwait(false);
                var coverage = await InventoryCheck.CompareAsync(source, cancellationToken).ConfigureAwait(false);
                var profile = await ColumnProfile.ProfileAsync(source, cancellationToken).ConfigureAwait(false);
                var people = await PeopleMentions.CountAsync(source, cancellationToken).ConfigureAwait(false);
                var anomalies = await Anomalies.ReadAsync(source, cancellationToken).ConfigureAwait(false);
                var imageValues = new List<string>();
                var images = await ImageFacts.ReadAsync(source, imageValues, cancellationToken).ConfigureAwait(false);
                if (hooks?.BetweenEvidence is { } between)
                {
                    await between(cancellationToken).ConfigureAwait(false);
                }

                var after = await WriteEvidence.CaptureAsync(source, cancellationToken).ConfigureAwait(false);
                return new SchemaRead(facts, coverage, constraints, profile, people, anomalies, images, imageValues, before, after);
            }
        }
    }

    private sealed record SchemaRead(SchemaFacts Facts, InventoryResult Coverage, ConstraintFacts Constraints, ColumnProfileResult Profile, PeopleMentionsResult People, AnomalyCounts Anomalies, ImageCounts Images, IReadOnlyList<string> ImageValues, WriteEvidenceSnapshot Before, WriteEvidenceSnapshot After);
}

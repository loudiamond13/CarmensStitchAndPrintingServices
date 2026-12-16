using System.Data;
using System.Globalization;
using Csps.Application.Security;
using Csps.Domain.Time;
using Csps.Legacy.Shared.People;
using Csps.Legacy.Shared.Source;
using Csps.LegacyFitCheck.Findings;
using Csps.LegacyFitCheck.Mapping;
using Csps.LegacyFitCheck.Source;
using Csps.LegacyFitCheck.Trial;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace Csps.LegacyFitCheck.Discovery;

/// <summary>
/// The review verb: reads the legacy restore and the private live copy, read-only, and writes a counts-only summary and a private
/// people-pairs file under _local. Both targets are checked before any read. The console gets counts and relative paths only, and a
/// failure names the exception type or an overrides line number only, because console text can reach logs and transcripts.
/// </summary>
internal static class ReviewRunner
{
    private const string OverridesFileName = "people-overrides.md";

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
            var overrides = await ReadOverridesAsync(localRoot, cancellationToken).ConfigureAwait(false);
            if (overrides.Failure is { } overridesFailure)
            {
                await error.WriteLineAsync(overridesFailure).ConfigureAwait(false);
                return Program.Failed;
            }

            var clock = await new ToolCalendar(time).GetClockAsync(cancellationToken).ConfigureAwait(false);
            var read = await ReadAsync(
                LegacySource.Prepare(targets.LegacyConnectionString),
                LiveCopySource.Prepare(targets.LiveCopyConnectionString),
                overrides.Value,
                clock,
                hooks,
                cancellationToken).ConfigureAwait(false);
            if (WriteEvidence.Compare(read.Before, read.After) == WriteEvidenceVerdict.Changed)
            {
                await error.WriteLineAsync("Failed: the restore changed during the run.").ConfigureAwait(false);
                return Program.Failed;
            }

            if (read.Summary.People.Problems.Count > 0)
            {
                foreach (var problem in read.Summary.People.Problems)
                {
                    var reason = problem.Kind switch
                    {
                        OverrideProblemKind.UnknownStaff => "names no CSPS staff account",
                        OverrideProblemKind.SharedStaff => "names a CSPS staff account that another legacy staff member also has",
                        _ => "names no legacy staff number",
                    };
                    await error.WriteLineAsync(string.Create(CultureInfo.InvariantCulture, $"Failed: {OverridesFileName} line {problem.Line} {reason}.")).ConfigureAwait(false);
                }

                return Program.Failed;
            }

            var now = time.GetLocalNow();
            var rendered = ReviewRenderer.RenderSummary(read.Summary, now);
            var privacy = PrivacySelfCheck.Examine(rendered, read.ReadValues, read.AllowedWords);
            if (privacy.Verdict != PrivacyVerdict.Clean)
            {
                await error.WriteLineAsync($"Failed: the summary held a personal value in section '{privacy.Section}', so it was not written.").ConfigureAwait(false);
                return Program.Failed;
            }

            // The pairs file is meant to hold names, so it skips the privacy check and is written under _local only.
            var pairsText = ReviewRenderer.RenderPeoplePairs(read.Summary.People.Pairs, read.LegacyPeople, read.LiveStaffRows, now);
            var pairsPath = await FindingsWriter.WriteDiscoveryFileAsync(localRoot, "people-pairs", pairsText, time, cancellationToken).ConfigureAwait(false);
            var unfinishedText = ReviewRenderer.RenderUnfinishedOrders(read.Summary.Orders, now);
            var unfinishedPath = await FindingsWriter.WriteDiscoveryFileAsync(localRoot, "unfinished-orders", unfinishedText, time, cancellationToken).ConfigureAwait(false);
            var previewText = ReviewRenderer.RenderBalancePreview(read.Summary.Preview, now);
            var previewPath = await FindingsWriter.WriteDiscoveryFileAsync(localRoot, "balance-preview", previewText, time, cancellationToken).ConfigureAwait(false);
            var path = await FindingsWriter.WriteDiscoveryFileAsync(localRoot, "review-summary", rendered, time, cancellationToken).ConfigureAwait(false);
            var counts = read.Summary.People.Counts;
            if (LiveCopyWarning(read.LiveCopyReadOnly) is { } warning)
            {
                await output.WriteLineAsync(warning).ConfigureAwait(false);
            }

            await output.WriteLineAsync($"Review summary (counts only): {path}").ConfigureAwait(false);
            await output.WriteLineAsync($"People pairs (private, never committed): {pairsPath}").ConfigureAwait(false);
            await output.WriteLineAsync($"Unfinished orders (private, never committed): {unfinishedPath}").ConfigureAwait(false);
            await output.WriteLineAsync($"Balance preview (private, never committed): {previewPath}").ConfigureAwait(false);
            await output.WriteLineAsync(string.Create(CultureInfo.InvariantCulture, $"Legacy users: {read.Summary.LegacyUsers}")).ConfigureAwait(false);
            await output.WriteLineAsync(string.Create(CultureInfo.InvariantCulture, $"CSPS staff on the live copy: {read.Summary.LiveStaff}")).ConfigureAwait(false);
            await output.WriteLineAsync(string.Create(CultureInfo.InvariantCulture, $"Ambiguous: {counts.Ambiguous}")).ConfigureAwait(false);
            await output.WriteLineAsync(string.Create(CultureInfo.InvariantCulture, $"Role rule flags: {counts.RoleFlags}")).ConfigureAwait(false);
            await output.WriteLineAsync(string.Create(CultureInfo.InvariantCulture, $"Unfinished orders: {read.Summary.Orders.Unfinished}")).ConfigureAwait(false);
            await output.WriteLineAsync(string.Create(CultureInfo.InvariantCulture, $"Staff whose balance changes: {read.Summary.Preview.StaffChanged}")).ConfigureAwait(false);
            return Program.Succeeded;
        }
        catch (Exception exception)
        {
            await error.WriteLineAsync($"Failed: {exception.GetType().Name}").ConfigureAwait(false);
            return Program.Failed;
        }
    }

    // The review never writes, but the owner expects the live copy to be marked read-only (D-65), so a writable copy gets one fixed line.
    internal static string? LiveCopyWarning(bool isReadOnly) =>
        isReadOnly ? null : "Warning: the live copy is not marked read-only. Run the drill script with -MakeReadOnly before review.";

    // The live copy's is_read_only flag from sys.databases, read through the guarded context. Fails closed unless the server lists exactly one match.
    private static async Task<bool> ReadLiveCopyReadOnlyAsync(string liveConnectionString, CancellationToken cancellationToken)
    {
        var name = new SqlConnectionStringBuilder(liveConnectionString).InitialCatalog;
        var context = DiscoveryDbContext.Open(liveConnectionString);
        await using (context.ConfigureAwait(false))
        {
            var flags = await context.CatalogDatabases
                .Where(database => database.Name == name)
                .Select(static database => database.IsReadOnly)
                .Take(2)
                .ToListAsync(cancellationToken)
                .ConfigureAwait(false);

            return flags.Count == 1
                ? flags[0]
                : throw new InvalidOperationException("The live copy is not in the server's database list, so its read-only flag cannot be read.");
        }
    }

    // Reads the owner's overrides only if the file exists. The _local folder, the findings folder and the file must not be links, and a bad
    // line is reported by number only, so the file's text never reaches the console.
    private static async Task<OverridesRead> ReadOverridesAsync(string localRoot, CancellationToken cancellationToken)
    {
        var target = FindingsWriter.ResolveTarget(localRoot, FindingsWriter.DiscoverySubFolder, OverridesFileName);
        var folder = Path.GetDirectoryName(target)!;
        var root = Path.GetDirectoryName(folder)!;
        if (IsLink(new DirectoryInfo(root)) || IsLink(new DirectoryInfo(folder)) || IsLink(new FileInfo(target)))
        {
            return new OverridesRead(PeopleOverrides.Empty, "Failed: the _local folder and people-overrides.md must not be links.");
        }

        if (!File.Exists(target))
        {
            return new OverridesRead(PeopleOverrides.Empty, null);
        }

        var text = await File.ReadAllTextAsync(target, cancellationToken).ConfigureAwait(false);
        try
        {
            return new OverridesRead(PeopleOverrides.Parse(text), null);
        }
        catch (PeopleOverridesFormatException exception)
        {
            return new OverridesRead(PeopleOverrides.Empty, string.Create(CultureInfo.InvariantCulture, $"Failed: {OverridesFileName} line {exception.Line} is not in the form `Legacy staff N: email or none`."));
        }
    }

    private static bool IsLink(FileSystemInfo info) =>
        info.LinkTarget is not null || (info.Exists && info.Attributes.HasFlag(FileAttributes.ReparsePoint));

    private static async Task<ReviewRead> ReadAsync(string legacyConnectionString, string liveConnectionString, PeopleOverrides overrides, BusinessClock clock, FitCheckHooks? hooks, CancellationToken cancellationToken)
    {
        var source = DiscoveryDbContext.Open(legacyConnectionString);
        await using (source.ConfigureAwait(false))
        {
            // One transaction around each copy's read window, never committed: disposal rolls it back.
            var transaction = await source.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted, cancellationToken).ConfigureAwait(false);
            await using (transaction.ConfigureAwait(false))
            {
                var before = await WriteEvidence.CaptureAsync(source, cancellationToken).ConfigureAwait(false);

                // Four columns of each user and no credential column: just enough to match people.
                var legacyPeople = await source.AspNetUsers
                    .Select(static user => new FullAspNetUsersRow { Id = user.Id, UserName = user.UserName, Email = user.Email, FirstName = user.FirstName, LastName = user.LastName })
                    .ToListAsync(cancellationToken)
                    .ConfigureAwait(false);
                var legacyRoles = await source.AspNetRoles
                    .Select(static role => new FullAspNetRolesRow { Id = role.Id, Name = role.Name })
                    .ToListAsync(cancellationToken)
                    .ConfigureAwait(false);
                var legacyUserRoles = await source.AspNetUserRoles
                    .Select(static link => new FullAspNetUserRolesRow { UserId = link.UserId, RoleId = link.RoleId })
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
                        var liveCopyReadOnly = await ReadLiveCopyReadOnlyAsync(liveConnectionString, cancellationToken).ConfigureAwait(false);

                        var orders = await ReadOrdersAsync(legacyConnectionString, clock, cancellationToken).ConfigureAwait(false);
                        var liveSums = await LiveCopyReader.ReadSumsAsync(live, [.. staff.Select(static person => person.Id)], cancellationToken).ConfigureAwait(false);
                        var legacyMoney = await ReadMoneyAsync(source, orders.ImportableOrderIds, cancellationToken).ConfigureAwait(false);

                        if (hooks?.BetweenEvidence is { } between)
                        {
                            await between(cancellationToken).ConfigureAwait(false);
                        }

                        var after = await WriteEvidence.CaptureAsync(source, cancellationToken).ConfigureAwait(false);
                        List<string?> values = [.. legacyPeople.SelectMany(static user => new[] { user.UserName, user.Email, user.FirstName, user.LastName })];
                        values.AddRange(staff.SelectMany(static person => new[] { person.Email, person.FirstName, person.LastName }));
                        var people = PeopleProposal.Build(legacyPeople, legacyRoles, legacyUserRoles, staff, overrides);
                        var preview = BalancePreview.Build(liveSums, people.Pairs, legacyPeople, legacyMoney);

                        // The words the summary prints that a person's name may equal: legacy statuses and roles, CSPS roles and the fixed vocabulary.
                        var allowed = orders.StatusWords
                            .Concat(legacyRoles.Select(static role => role.Name).Where(static name => !string.IsNullOrWhiteSpace(name)).Select(static name => name!.Trim()))
                            .Concat([Roles.Admin, Roles.Manager])
                            .Concat(ReviewRenderer.Vocabulary)
                            .ToList();
                        return new ReviewRead(new ReviewSummary(legacyPeople.Count, staff.Count, listFacts, people, orders.Result, preview), values, allowed, legacyPeople, staff, before, after, liveCopyReadOnly);
                    }
                }
            }
        }
    }

    // Only the columns the preview needs: the person text, the amount, the deleted mark and the order link. Nothing is saved.
    private static async Task<LegacyMoney> ReadMoneyAsync(DiscoveryDbContext source, IReadOnlySet<int> importableOrderIds, CancellationToken cancellationToken)
    {
        var payments = await source.Payments
            .Select(static payment => new FullPaymentsRow { PaymentId = payment.PaymentId, OrderId = payment.OrderId, PaidTo = payment.PaidTo, Amount = payment.Amount, IsDeleted = payment.IsDeleted })
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);
        var expenses = await source.Expenses
            .Select(static expense => new FullExpensesRow { ExpenseId = expense.ExpenseId, OrderId = expense.OrderId, IsCompanyExpenses = expense.IsCompanyExpenses, PaidBy = expense.PaidBy, Amount = expense.Amount, SpentDate = expense.SpentDate })
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);
        var transfers = await source.MoneyTransfers
            .Select(static transfer => new FullMoneyTransfersRow { MoneyTransfersId = transfer.MoneyTransfersId, TransferFrom = transfer.TransferFrom, TransferTo = transfer.TransferTo, TransferAmount = transfer.TransferAmount })
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);
        var deletedOrders = await source.Orders
            .Where(static order => order.IsDeleted == true)
            .Select(static order => order.OrderId)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);
        return new LegacyMoney(payments, expenses, transfers, deletedOrders.ToHashSet(), importableOrderIds);
    }

    // Its own read context and never-committed transaction: the order read uses the check's model, and nothing is saved.
    private static async Task<OrdersRead> ReadOrdersAsync(string legacyConnectionString, BusinessClock clock, CancellationToken cancellationToken)
    {
        var context = LegacyDbContext.Open(legacyConnectionString);
        await using (context.ConfigureAwait(false))
        {
            var transaction = await context.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted, cancellationToken).ConfigureAwait(false);
            await using (transaction.ConfigureAwait(false))
            {
                var set = await LegacyOrderSet.ReadAsync(context, cancellationToken).ConfigureAwait(false);
                var result = UnfinishedOrders.Build(set, clock.UtcNow, clock.Today);
                var words = set.StatusNames.Values.Where(static word => !string.IsNullOrWhiteSpace(word)).Select(static word => word!.Trim()).ToList();

                // An order the draft mapping can place has a snapshot; the others (no date, unknown status, deleted) are not imported.
                var importable = set.Orders.Where((_, index) => set.Mapped[index].Snapshot is not null).Select(static order => order.OrderId).ToHashSet();
                return new OrdersRead(result, words, importable);
            }
        }
    }

    private sealed record OrdersRead(UnfinishedOrdersResult Result, IReadOnlyList<string> StatusWords, IReadOnlySet<int> ImportableOrderIds);

    private sealed record OverridesRead(PeopleOverrides Value, string? Failure);

    private sealed record ReviewRead(
        ReviewSummary Summary,
        IReadOnlyList<string?> ReadValues,
        IReadOnlyList<string> AllowedWords,
        IReadOnlyList<FullAspNetUsersRow> LegacyPeople,
        IReadOnlyList<LiveStaff> LiveStaffRows,
        WriteEvidenceSnapshot Before,
        WriteEvidenceSnapshot After,
        bool LiveCopyReadOnly);
}

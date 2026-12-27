using Csps.Legacy.Shared.Source;
using Csps.LegacyMigration.Reconciliation;
using Csps.LegacyMigration.Reports;
using Microsoft.Data.SqlClient;

namespace Csps.LegacyMigration.Tests;

/// <summary>
/// Every value a run reads reaches the committed summary's privacy check (T-16-73). Each fact plants a made-up value in one source, prints it
/// through a planted row, and expects the summary to be refused. A source dropped from the read values makes its fact fail.
/// </summary>
public sealed class ReconcileReadValuesTests
{
    private const string Planted = "Zzyx Quibble";

    private static readonly DateTimeOffset Now = new(2026, 12, 16, 17, 0, 0, TimeSpan.Zero);

    private static readonly Dictionary<string, Action<Run>> Sources = new(StringComparer.Ordinal)
    {
        ["legacy order name"] = static run => run.Sides.Orders[0].OrderName = Planted,
        ["legacy order note"] = static run => run.Sides.Orders[0].Note = Planted,
        ["legacy item description"] = static run => run.Sides.Items[0].Description = Planted,
        ["legacy discount description"] = static run => run.Sides.Discounts[0].Description = Planted,
        ["legacy expense description"] = static run => run.Sides.Expenses[0].Description = Planted,
        ["legacy user name"] = static run => run.Sides.Users.Add(new FullAspNetUsersRow { Id = "U1", UserName = Planted }),
        ["legacy user email"] = static run => run.Sides.Users.Add(new FullAspNetUsersRow { Id = "U1", Email = Planted }),
        ["legacy user names"] = static run => run.Sides.Users.Add(new FullAspNetUsersRow { Id = "U1", FirstName = "Zzyx", LastName = "Quibble" }),
        ["legacy transfer from"] = static run => run.Sides.Transfers.Add(new FullMoneyTransfersRow { TransferFrom = Planted }),
        ["legacy transfer to"] = static run => run.Sides.Transfers.Add(new FullMoneyTransfersRow { TransferTo = Planted }),
        ["legacy transfer creator"] = static run => run.Sides.Transfers.Add(new FullMoneyTransfersRow { TransferBy = Planted }),
        ["legacy transfer updater"] = static run => run.Sides.Transfers.Add(new FullMoneyTransfersRow { UpdatedBy = Planted }),
        ["target order number"] = static run => run.Sides.Csps[0] = run.Sides.Csps[0] with { Number = Planted },
        ["target malformed number"] = static run => run.Sides.MalformedLegacyNumbers.Add(Planted),
        ["target customer name"] = static run => run.Sides.Csps[0] = run.Sides.Csps[0] with { CustomerName = Planted },
        ["target note line"] = static run => run.Sides.Csps[0] = run.Sides.Csps[0] with { Notes = "first line\n" + Planted },
        ["target item description"] = static run => run.Sides.Csps[0] = run.Sides.Csps[0] with { Items = [run.Sides.Csps[0].Items[0] with { Description = Planted }] },
        ["target discount reason"] = static run => run.Sides.Csps[0] = run.Sides.Csps[0] with { Discounts = [run.Sides.Csps[0].Discounts[0] with { Reason = Planted }] },
        ["target expense description"] = static run => run.Sides.Csps[0] = run.Sides.Csps[0] with { Expenses = [run.Sides.Csps[0].Expenses[0] with { Description = Planted }] },
        ["target company expense description"] = static run => run.Sides.Company[0] = run.Sides.Company[0] with { Description = Planted },
        ["target transfer note"] = static run => run.Sides.CspsTransfers.Add(new CspsTransfer(ReconcileTestSides.Ada, ReconcileTestSides.Bea, 1m, new DateOnly(2025, 5, 1), Planted, false, false, null, default, null, null)),
        ["target user display name"] = static run => run.Sides.UserNames[Guid.NewGuid()] = Planted,
        ["target staff email"] = static run => run.Sides.StaffAccounts.Add(Staff(Planted, "Ada", "Example")),
        ["target staff first name"] = static run => run.Sides.StaffAccounts.Add(Staff("a@example.invalid", Planted, "Example")),
        ["target staff last name"] = static run => run.Sides.StaffAccounts.Add(Staff("a@example.invalid", "Ada", Planted)),
        ["source server"] = static run => run.SourceServer = Planted,
        ["source database"] = static run => run.SourceDatabase = Planted,
        ["target server"] = static run => run.TargetServer = Planted,
        ["target database"] = static run => run.TargetDatabase = Planted,
    };

    public static TheoryData<string> SourceNames => [.. Sources.Keys];

    [Theory]
    [MemberData(nameof(SourceNames))]
    public void AValueReadFromEachSourceIsRefusedInTheSummary(string source)
    {
        using var folder = new ReportTempFolder();
        var run = new Run();
        Sources[source](run);

        var outcome = ReconcileCommand.Finish(run.Request(folder.SummaryPath), run.Sides.BuildLegacy(), run.Sides.BuildCsps(), PlantedRows());

        outcome.Summary.ShouldNotBeNull().Refusal.ShouldBe(ReportRefusal.HeldPersonalValue);
        outcome.Summary.Section.ShouldBe("Transformed by reason");
        File.Exists(folder.SummaryPath).ShouldBeFalse();
    }

    [Fact]
    public void WithNothingPlantedTheSameRowsAreWritten()
    {
        using var folder = new ReportTempFolder();
        var run = new Run();

        var outcome = ReconcileCommand.Finish(run.Request(folder.SummaryPath), run.Sides.BuildLegacy(), run.Sides.BuildCsps(), PlantedRows());

        outcome.Summary.ShouldNotBeNull().Written.ShouldBeTrue();
        File.Exists(folder.SummaryPath).ShouldBeTrue();
    }

    [Fact]
    public void TheReadValuesHoldEverySourceAndTheFourConnectionFacts()
    {
        var run = new Run { SourceServer = "host-a", SourceDatabase = "db-a", TargetServer = "host-b", TargetDatabase = "db-b" };

        var values = ReconcileCommand.ReadValues(run.Sides.BuildLegacy(), run.Sides.BuildCsps(), run.Request("summary.md")).ToList();

        values.ShouldContain("host-a");
        values.ShouldContain("db-a");
        values.ShouldContain("host-b");
        values.ShouldContain("db-b");
        values.ShouldContain("ORD-2025-L0001");
        values.ShouldContain("Polo");
    }

    private static StaffAccount Staff(string email, string first, string last) => new(Guid.NewGuid(), email, first, last, true, false);

    private static RowComparisonResult PlantedRows() =>
        new([new TransformedRow(ReconcileEntity.Orders, 1, $"text.trimmed {Planted}")], [], [], []);

    private sealed class Run
    {
        public ReconcileTestSides Sides { get; } = ReconcileTestSides.Clean();

        public string SourceServer { get; set; } = "legacy-host";

        public string SourceDatabase { get; set; } = "legacy-db";

        public string TargetServer { get; set; } = "target-host";

        public string TargetDatabase { get; set; } = "target-db";

        public ReconcileRequest Request(string summaryPath) =>
            new(Connection(SourceServer, SourceDatabase), Connection(TargetServer, TargetDatabase), null, summaryPath, ReportTempFolder.Clock(Now));

        private static string Connection(string server, string database) => new SqlConnectionStringBuilder { DataSource = server, InitialCatalog = database }.ConnectionString;
    }
}

using System.Diagnostics;
using Csps.LegacyMigration.Reconciliation;
using Csps.LegacyMigration.Reports;

namespace Csps.LegacyMigration.Tests;

/// <summary>
/// The private report goes only inside the repository's own <c>_local</c> folder (T-16-74). The folder and the <c>_local</c> root are resolved
/// through links first, so a link, a <c>..</c> segment or an outside folder named <c>_local</c> cannot pass.
/// </summary>
public sealed class ReportFolderTests
{
    private const int LinkCommandLimitMilliseconds = 10_000;

    [Theory]
    [InlineData("_local", true)]
    [InlineData("_local/legacy-migration", true)]
    [InlineData("_local/not/yet/created/folder", true)]
    [InlineData("reports", false)]
    [InlineData("_local/../reports", false)]
    [InlineData("_locals/x", false)]
    [InlineData("local/x", false)]
    public void OnlyTheFolderUnderTheRepositoryLocalIsInside(string relative, bool inside)
    {
        using var folder = new ReportTempFolder();
        Directory.CreateDirectory(Path.Combine(folder.Root, "_local", "legacy-migration"));

        LocalFolder.IsInside(Path.Combine(folder.Root, relative), folder.Root).ShouldBe(inside);
    }

    [Fact]
    public void AnOutsideFolderThatHoldsALocalSegmentIsNotInsideTheRepositoryLocal()
    {
        using var folder = new ReportTempFolder();
        var outer = Path.Combine(folder.Root, "_local", "sync", "repo");
        var root = Path.Combine(outer, "work");
        Directory.CreateDirectory(root);

        LocalFolder.IsInside(Path.Combine(outer, "docs"), root).ShouldBeFalse();
        LocalFolder.IsInside(Path.Combine(root, "docs"), root).ShouldBeFalse();
        LocalFolder.IsInside(Path.Combine(root, "_local", "docs"), root).ShouldBeTrue();
    }

    [Fact]
    public void ALinkInsideLocalThatPointsOutsideIsOutsideAndALinkThatStaysInsideIsInside()
    {
        using var folder = new ReportTempFolder();
        var local = Path.Combine(folder.Root, "_local");
        var outside = Path.Combine(folder.Root, "outside");
        var inside = Path.Combine(local, "real");
        Directory.CreateDirectory(outside);
        Directory.CreateDirectory(inside);
        var outLink = Path.Combine(local, "link-out");
        var inLink = Path.Combine(local, "link-in");
        if (!TryLink(outLink, outside) || !TryLink(inLink, inside))
        {
            Assert.Skip("This machine cannot create a directory link, so the link facts were not run.");
        }

        LocalFolder.IsInside(Path.Combine(outLink, "reports"), folder.Root).ShouldBeFalse();
        LocalFolder.IsInside(outLink, folder.Root).ShouldBeFalse();
        LocalFolder.IsInside(Path.Combine(inLink, "reports"), folder.Root).ShouldBeTrue();
    }

    [Fact]
    public void WithNoRootGivenTheFolderThatHoldsTheSolutionFileIsUsed()
    {
        var root = LocalFolder.FindRepositoryRoot().ShouldNotBeNull();

        File.Exists(Path.Combine(root, "Csps.slnx")).ShouldBeTrue();
        LocalFolder.IsInside(Path.Combine(root, "_local", "legacy-migration"), null).ShouldBeTrue();
        LocalFolder.IsInside(Path.Combine(root, "docs"), null).ShouldBeFalse();
    }

    [Fact]
    public void WhenNoSolutionFileIsFoundTheFolderIsRefused()
    {
        using var folder = new ReportTempFolder();
        Directory.CreateDirectory(folder.Root);

        LocalFolder.FindRepositoryRoot([folder.Root]).ShouldBeNull();
        LocalFolder.IsInside(folder.PrivateFolder, string.Empty).ShouldBeFalse();
    }

    [Fact]
    public void ARefusedFolderCreatesNothing()
    {
        using var folder = new ReportTempFolder();
        var outside = Path.Combine(folder.Root, "reports");
        var empty = Reconciler.Compare(LegacySide.Empty, CspsSide.Empty);

        var outcome = PrivateReport.Save(outside, empty, RowComparisonResult.Empty, new Dictionary<Guid, string>(), DateTimeOffset.UnixEpoch, folder.Root);

        outcome.Refusal.ShouldBe(ReportRefusal.FolderOutsideLocal);
        Directory.Exists(outside).ShouldBeFalse();
        Directory.Exists(folder.Root).ShouldBeFalse();
    }

    [Fact]
    public void ALocalFolderThatIsItselfALinkIsRefusedWithItsOwnKindAndCreatesNothing()
    {
        using var folder = new ReportTempFolder();
        var elsewhere = Path.Combine(folder.Root, "elsewhere", "_local");
        Directory.CreateDirectory(elsewhere);
        var local = Path.Combine(folder.Root, "_local");
        if (!TryLink(local, elsewhere))
        {
            Assert.Skip("This machine cannot create a directory link, so the _local link fact was not run.");
        }

        var empty = Reconciler.Compare(LegacySide.Empty, CspsSide.Empty);

        var outcome = PrivateReport.Save(Path.Combine(local, "legacy-migration"), empty, RowComparisonResult.Empty, new Dictionary<Guid, string>(), DateTimeOffset.UnixEpoch, folder.Root);

        outcome.Refusal.ShouldBe(ReportRefusal.LocalFolderIsALink);
        Directory.Exists(Path.Combine(elsewhere, "legacy-migration")).ShouldBeFalse();
        LocalFolder.IsItselfALink(folder.Root).ShouldBeTrue();
    }

    [Fact]
    public void ARealLocalFolderIsNotALink()
    {
        using var folder = new ReportTempFolder();
        Directory.CreateDirectory(Path.Combine(folder.Root, "_local"));

        LocalFolder.IsItselfALink(folder.Root).ShouldBeFalse();
    }

    [Fact]
    public async Task ALocalLinkRefusalPrintsItsOwnLineOnTheErrorStreamWithNoPath()
    {
        var outcome = new ReconcileOutcome(
            ReconcileCommand.ReportRefused,
            Reconciler.Compare(LegacySide.Empty, CspsSide.Empty),
            null,
            ReportWriteResult.Refused(ReportRefusal.LocalFolderIsALink));
        using var output = new StringWriter();
        using var error = new StringWriter();

        await new RunLog(output, error, dryRun: false).ReconciledAsync(outcome);

        error.ToString().Trim().ShouldBe("Not written: the private report, because the private _local folder is a link to another place, which is refused on purpose.");
        error.ToString().ShouldNotContain(Path.DirectorySeparatorChar.ToString());
    }

    // A symbolic link when the machine allows it, else a junction made with the system command. Its input is closed at once, its output is
    // drained, and it gets ten seconds: a command that does not finish is killed and fails the fact.
    private static bool TryLink(string link, string target)
    {
        try
        {
            Directory.CreateSymbolicLink(link, target);
            return true;
        }
        catch (Exception ex) when (ex is UnauthorizedAccessException or IOException)
        {
            if (!OperatingSystem.IsWindows())
            {
                return false;
            }
        }

        var start = new ProcessStartInfo("cmd.exe")
        {
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
        };
        start.ArgumentList.Add("/c");
        start.ArgumentList.Add("mklink");
        start.ArgumentList.Add("/J");
        start.ArgumentList.Add(link);
        start.ArgumentList.Add(target);
        using var process = Process.Start(start) ?? throw new InvalidOperationException("The link command did not start.");
        process.StandardInput.Close();
        var drained = Task.WhenAll(
            process.StandardOutput.ReadToEndAsync(TestContext.Current.CancellationToken),
            process.StandardError.ReadToEndAsync(TestContext.Current.CancellationToken));
        if (!process.WaitForExit(LinkCommandLimitMilliseconds))
        {
            process.Kill(entireProcessTree: true);
            Assert.Fail("The link command did not finish within ten seconds.");
        }

        drained.GetAwaiter().GetResult();
        return process.ExitCode == 0 && Directory.Exists(link);
    }
}

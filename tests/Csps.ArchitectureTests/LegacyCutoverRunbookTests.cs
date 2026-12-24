namespace Csps.ArchitectureTests;

/// <summary>
/// Doc facts for the Phase 17 cutover wording (threat T-17-04): the requirements, the roadmap and the guides say what the
/// owner decided (17 D-03, D-05, D-08 and 15 D-09), so an old promise cannot come back.
/// </summary>
public sealed class LegacyCutoverRunbookTests
{
    private const string RequirementsPath = ".planning/REQUIREMENTS.md";
    private const string RoadmapPath = ".planning/ROADMAP.md";
    private const string PhaseHeading = "### Phase 17: Legacy Data Cutover";
    private const string BackupGuidePath = "docs/operations/backup-restore.md";
    private const string CloudinaryGuidePath = "docs/operations/cloudinary-setup.md";
    private const string CompanyExpensesPath = "docs/api/company-expenses.md";

    [Fact]
    public void TheCutoverRequirementsFollowTheOwnersRulings()
    {
        var requirements = MarkdownDoc.Read(RequirementsPath);
        var ready = RequirementLine(requirements, "CUT-01");
        var day = RequirementLine(requirements, "CUT-02");
        var after = RequirementLine(requirements, "CUT-03");

        ready.ShouldContain("17 D-05");
        ready.ShouldContain("by hand");
        day.ShouldContain("17 D-03");
        day.ShouldContain("a few days before");
        after.ShouldContain("17 D-08");
        after.ShouldContain("2 weeks");

        foreach (var line in new[] { ready, day, after })
        {
            line.ShouldNotContain("scheduled", Case.Insensitive);
            line.ShouldNotContain("set-password", Case.Insensitive);
            line.ShouldNotContain("password email", Case.Insensitive);
        }
    }

    [Fact]
    public void TheRoadmapPutsTheDeployBeforeTheImport()
    {
        var section = MarkdownDoc.SectionAfter(MarkdownDoc.Read(RoadmapPath), PhaseHeading);
        var criteria = Block(section, "**Success Criteria**", "**Owner decisions to close");

        var deploy = criteria.FindIndex(line => line.Contains("deployed and smoke tested", StringComparison.Ordinal));
        var notice = criteria.FindIndex(line => line.Contains("maintenance notice", StringComparison.Ordinal));
        deploy.ShouldBeGreaterThanOrEqualTo(0, "The success criteria must name the deploy and smoke test.");
        criteria[deploy].ShouldContain("17 D-03");
        criteria[deploy].ShouldContain("few days before");
        notice.ShouldBeGreaterThan(deploy, "The deploy and smoke test come before the maintenance notice.");
        criteria.Skip(notice).ShouldNotContain(line => line.Contains("smoke test", StringComparison.OrdinalIgnoreCase));

        criteria.ShouldContain(line => line.Contains("by hand on the host every month (17 D-05)", StringComparison.Ordinal));
        criteria.ShouldContain(line => line.Contains("2 weeks (17 D-08)", StringComparison.Ordinal));
        var prerequisites = Block(section, "**Owner prerequisites:**", "**Research flag:**");
        prerequisites.ShouldContain(line => line.Contains("by hand", StringComparison.Ordinal) && line.Contains("every month", StringComparison.Ordinal));

        var decisions = section.Single(line => line.StartsWith("**Owner decisions to close", StringComparison.Ordinal));
        foreach (var ruling in new[] { "17 D-01", "D-08", "D-10", "D-13" })
        {
            decisions.ShouldContain(ruling);
        }

        var flag = section.Single(line => line.StartsWith("**Research flag:**", StringComparison.Ordinal));
        flag.ShouldContain("Closed");
        flag.ShouldContain("16-LIVE-DRY-RUN.md");

        section.ShouldNotContain(line => line.Contains("scheduled DB backups", StringComparison.OrdinalIgnoreCase)
            || line.Contains("scheduled backups", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void TheBackupGuideSaysTheMonthlyBackupIsByHand()
    {
        var guide = MarkdownDoc.Read(BackupGuidePath);

        guide.ShouldContain("17 D-05");
        guide.ShouldContain("D-51");
        guide.ShouldContain("every month");
        guide.ShouldNotContain("open decision", Case.Insensitive);
    }

    [Fact]
    public void NoGuideAsksTheImportToMarkStaff()
    {
        // Joined into one line, because the old sentence wraps.
        var guide = string.Join(' ', MarkdownDoc.Lines(MarkdownDoc.Read(CompanyExpensesPath)));

        guide.ShouldNotContain("import must mark", Case.Insensitive);
    }

    [Fact]
    public void TheCloudinaryGuideNamesTheBackupRuling()
    {
        var guide = MarkdownDoc.Read(CloudinaryGuidePath);

        guide.ShouldContain("17 D-05");
        guide.ShouldNotContain("backups are deferred", Case.Insensitive);
    }

    private static string RequirementLine(string requirements, string id) =>
        MarkdownDoc.Lines(requirements).Single(line => line.StartsWith("- [", StringComparison.Ordinal) && line.Contains($"**{id}**:", StringComparison.Ordinal));

    // The lines from the one that starts with the first label up to the one that starts with the next label.
    private static List<string> Block(List<string> section, string from, string to)
    {
        var start = section.FindIndex(line => line.StartsWith(from, StringComparison.Ordinal));
        var end = section.FindIndex(line => line.StartsWith(to, StringComparison.Ordinal));
        start.ShouldBeGreaterThanOrEqualTo(0, $"The Phase 17 section needs its '{from}' line.");
        end.ShouldBeGreaterThan(start, $"The Phase 17 section needs '{to}' after '{from}'.");
        return section.GetRange(start, end - start);
    }
}

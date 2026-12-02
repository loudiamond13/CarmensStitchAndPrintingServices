namespace Csps.ArchitectureTests;

/// <summary>
/// 14 D-94 (R-46): the lockout runbook names the reviewed one-off unlock (D-20) as the preferred fix for a locked only
/// Manager, and bootstrap-manager as the last resort. The choice is made, so the page must not leave it open.
/// </summary>
public sealed class LockoutRunbookTests
{
    private const string RunbookPath = "docs/operations/lockout.md";

    [Fact]
    public void TheOneOffUnlockIsPreferredAndBootstrapManagerIsTheLastResort()
    {
        var section = OnlyManagerSection();

        section.ShouldContain("reviewed one-off unlock first", Case.Sensitive, "D-94: the one-off unlock is the first choice.");
        section.ShouldContain("keeps the existing account and its history", Case.Sensitive, "D-94: say why it is preferred.");
        section.ShouldContain("the last resort", Case.Sensitive, "D-94: bootstrap-manager is the last resort.");
        section.ShouldContain("14 D-94", Case.Sensitive, "Name the ruling so later readers do not ask again.");
    }

    [Fact]
    public void TheChoiceIsNoLongerLeftOpen() =>
        File.ReadAllText(RepoRoot.PathOf(RunbookPath)).ShouldNotContain("is the owner's decision", Case.Sensitive, "D-94 made the choice.");

    private static string OnlyManagerSection()
    {
        var text = File.ReadAllText(RepoRoot.PathOf(RunbookPath));
        const string heading = "## Only one Manager, and that Manager is locked";
        var start = text.IndexOf(heading, StringComparison.Ordinal);
        start.ShouldBeGreaterThanOrEqualTo(0, $"{RunbookPath} must keep the section '{heading}'.");
        var end = text.IndexOf("\n## ", start + heading.Length, StringComparison.Ordinal);
        return end < 0 ? text[start..] : text[start..end];
    }
}

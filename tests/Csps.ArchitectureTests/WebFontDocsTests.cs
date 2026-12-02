namespace Csps.ArchitectureTests;

/// <summary>
/// R-33, 14 D-121: the web docs say the font-swap layout shift is gone and list the e2e guard that keeps it gone.
/// </summary>
public sealed class WebFontDocsTests
{
    private const string BudgetsPath = "docs/web/budgets.md";
    private const string E2ePath = "docs/web/e2e.md";
    private const string LayoutShiftRowStart = "| `@layout-shift` |";

    [Fact]
    public void BudgetsGivesTheLayoutShiftAfterTheArialNarrowFix()
    {
        var text = MarkdownDoc.Read(BudgetsPath);

        foreach (var phrase in new[] { "Plan 14-41 (D-121) removed Arial Narrow from the Barlow fallback face", "0.0011 on `/products`", "0.0009 on `/contact`" })
        {
            text.ShouldContain(phrase, Case.Sensitive, $"{BudgetsPath} must say: {phrase}.");
        }
    }

    [Fact]
    public void E2eGuideListsTheLayoutShiftSpecAndWhereItCanFail()
    {
        var rows = MarkdownDoc.SectionAfter(MarkdownDoc.Read(E2ePath), "## 7. Tags")
            .Where(line => line.StartsWith(LayoutShiftRowStart, StringComparison.Ordinal))
            .ToList();
        rows.Count.ShouldBe(1, $"{E2ePath} must list the {LayoutShiftRowStart} tag once in its Tags table.");

        foreach (var phrase in new[] { "`layout-shift.spec.ts`", "holds every font file", "Chromium", "WebKit", "Arial Narrow", "`font-metrics.test.ts`" })
        {
            rows[0].ShouldContain(phrase, Case.Sensitive, $"The {LayoutShiftRowStart} row must say: {phrase}.");
        }
    }
}

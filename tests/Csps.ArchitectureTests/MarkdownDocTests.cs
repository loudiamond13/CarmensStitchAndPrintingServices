using static Csps.ArchitectureTests.MarkdownDoc;

namespace Csps.ArchitectureTests;

/// <summary>
/// The private-detail detectors the public docs are scanned with (security review and checklist). Each detector has a
/// sample it must catch and a sample it must leave alone, so a broken or too-wide pattern cannot pass silently.
/// </summary>
public sealed class MarkdownDocTests
{
    [Theory]
    [InlineData("email", "Write to owner@example.invalid for access.")]
    [InlineData("email", "Mail a.b+c@mail.example.org today.")]
    [InlineData("user profile path", "Saved in C:/Users/someone/project.")]
    [InlineData("user profile path", "Saved in C:\\Users\\someone\\project.")]
    [InlineData("work path", "Cloned to C:\\Work\\SomeShop\\repo.")]
    [InlineData("work path", "Cloned to C:/Work/SomeShop/repo.")]
    [InlineData("home path", "Cloned to /home/someone/repo.")]
    [InlineData("home path", "Cloned to /Users/someone/repo.")]
    [InlineData("connection string", "Server=db1;Database=x")]
    [InlineData("connection string", "Data Source=db1")]
    [InlineData("LocalDB name", "(localdb)\\MSSQLLocalDB")]
    [InlineData("IPv4 address", "The host answers on 192.0.2.10 today.")]
    [InlineData("URL host", "Open https://shop.invalid/admin to check.")]
    [InlineData("URL host", "Open http://192.0.2.10:8080/ to check.")]
    [InlineData("host name", "The database is on db1.example.net now.")]
    [InlineData("host name", "Mail goes through mail.example.org.")]
    public void EachDetectorCatchesItsSample(string detector, string sample) =>
        PrivateDetailsIn(sample).ShouldContain(found => found.StartsWith(detector + ": ", StringComparison.Ordinal), $"The {detector} detector must catch: {sample}");

    [Theory]
    [InlineData("email", "The step uses actions/checkout@v7.0.1 pinned by commit.")]
    [InlineData("email", "Install vite@8.0.3 and @typescript/native.")]
    [InlineData("user profile path", "The Users page is web/src/modules/admin/pages/Users/UsersPage.tsx.")]
    [InlineData("work path", "The Work folder note is docs/Work/notes.md.")]
    [InlineData("home path", "The page is web/src/modules/public/pages/home/Home.tsx.")]
    [InlineData("connection string", "The server answers 404, and the database name is masked.")]
    [InlineData("LocalDB name", "Tests use a local database per run.")]
    [InlineData("IPv4 address", "ZAP 2.17.0 and checkout@v7.0.1 are pinned.")]
    [InlineData("URL host", "See https://github.com/owner/repo, https://cwe.mitre.org/top25 and http://localhost:5115/health.")]
    [InlineData("URL host", "See https://www.example.com/page and https://learn.microsoft.com/aspnet.")]
    [InlineData("host name", "Files: deploy.test.ts, zap-triage.test.ts, web.config, Directory.Packages.props, security-review.md.")]
    [InlineData("host name", "Types: System.Net.Http and System.Text.Json. Lists: cwe.mitre.org and attack.mitre.org.")]
    public void EachDetectorLeavesItsLookAlikeAlone(string detector, string sample) =>
        PrivateDetailsIn(sample).ShouldBeEmpty($"The {detector} detector must not flag: {sample}");
}

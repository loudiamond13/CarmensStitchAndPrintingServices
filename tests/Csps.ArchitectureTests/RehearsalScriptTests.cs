using System.Text.RegularExpressions;

namespace Csps.ArchitectureTests;

/// <summary>
/// Text rules for the legacy rehearsal script (16 D-24 to D-27, D-37; threats T-16-51 to T-16-54). The script is never run here, because it restores the
/// real backup. The rules read its text: it names only the rehearsal database and the legacy restore, runs one fixed sqlcmd line over the generated
/// script file, restores through its own receipt, hands the Manager file only to a child process, prints none of its values, reads no input and times
/// each step.
/// </summary>
public sealed partial class RehearsalScriptTests
{
    private const string ScriptPath = "tools/scripts/Invoke-LegacyRehearsal.ps1";
    private const string SqlcmdLine = "sqlcmd -S \"(localdb)\\MSSQLLocalDB\" -d CSPS_Rehearsal -b -I -i $schemaPath | Out-Host";

    [Fact]
    public void TheScriptNamesOnlyTheRehearsalDatabaseAndTheLegacyRestore()
    {
        var script = ReadScript();

        var names = DatabaseNames(CodeOnly(script)).Distinct(StringComparer.Ordinal).ToList();
        names.ShouldContain("CSPS_Rehearsal");
        names.ShouldAllBe(static name => name == "CSPS_Rehearsal" || name == "CSPS_Legacy_Restore", "Only the rehearsal database and the legacy restore may be named.");
        foreach (var name in new[] { "CSPS_Dev", "CSPS_E2E", "BetsLLC", "CSPS_Test_" })
        {
            script.Contains(name, StringComparison.OrdinalIgnoreCase).ShouldBeFalse($"The script must never name {name}, not even in its help.");
        }

        var parameters = ParameterNames(script);
        parameters.ShouldBe(["StopAfterOrders"], "The databases and servers are fixed in the script, never parameters.");
    }

    [Theory]
    [InlineData("$a = 'CSPS_Rehearsal'", "CSPS_Rehearsal")]
    [InlineData("-d CSPS_Dev -b", "CSPS_Dev")]
    [InlineData("Database=CSPS_E2E;", "CSPS_E2E")]
    [InlineData("'CSPS_Legacy_Restore'", "CSPS_Legacy_Restore")]
    public void TheDatabaseScannerFindsEachName(string line, string expected) => DatabaseNames(line).ShouldBe([expected]);

    [Fact]
    public void TheDatabaseScannerIgnoresTheConnectionVariable() => DatabaseNames("$e['CSPS_BOOTSTRAP_CONNECTION'] = 1").ShouldBeEmpty();

    [Fact]
    public void TheOnlySqlcmdCallIsTheOneFixedLineOverTheGeneratedScript()
    {
        var code = CodeOnly(ReadScript());

        var calls = Lines(code).Select(static line => line.Trim()).Where(static line => SqlcmdCall().IsMatch(line)).ToList();
        calls.ShouldBe([SqlcmdLine], "sqlcmd runs once, on the generated script file only (16 D-37).");

        code.ShouldNotContain("Invoke-Sqlcmd", Case.Insensitive);
        Regex.IsMatch(code, @"sqlcmd[^\n]*\s-[Qq]\b", RegexOptions.CultureInvariant).ShouldBeFalse("No ad hoc query text is passed to sqlcmd.");
        code.ShouldContain("$schemaPath = Join-Path $workFolder 'rehearsal-schema.sql'", Case.Sensitive);
        code.ShouldContain("$workFolder = Join-Path $localRoot 'legacy-migration'", Case.Sensitive);
        code.ShouldContain("'--idempotent'", Case.Sensitive);
        code.ShouldContain("'--output', $schemaPath", Case.Sensitive);
    }

    [Fact]
    public void TheSqlcmdScannerFindsOnlyAStartOfLineCall()
    {
        SqlcmdCall().IsMatch("sqlcmd -S x").ShouldBeTrue();
        SqlcmdCall().IsMatch("& sqlcmd -S x").ShouldBeTrue();
        SqlcmdCall().IsMatch("Invoke-Native 'sqlcmd' @('-Q')").ShouldBeTrue();
        SqlcmdCall().IsMatch("Stop-Script 'sqlcmd was not found.'").ShouldBeFalse();
        SqlcmdCall().IsMatch("if ($null -eq (Get-Command sqlcmd -ErrorAction SilentlyContinue)) {").ShouldBeFalse();
    }

    [Fact]
    public void TheRestoreGoesThroughItsOwnReceiptAndNeverTouchesThePhaseThreeReceipt()
    {
        var script = ReadScript();
        var code = CodeOnly(script);

        code.ShouldContain("Restore-LegacyReceipt.ps1", Case.Sensitive);
        code.ShouldContain("$restoreReceiptPath = Join-Path $workFolder 'rehearsal-restore-receipt.md'", Case.Sensitive);
        code.ShouldContain("'-ReceiptPath', $restoreReceiptPath", Case.Sensitive);
        code.ShouldContain("'-MakeReadOnly'", Case.Sensitive);
        code.ShouldContain("'-Replace'", Case.Sensitive);
        code.ShouldContain("'-BakPath', $bakPath", Case.Sensitive);
        code.ShouldContain("legacy-20261006.bak", Case.Sensitive);
        script.ShouldNotContain("legacy-receipt.md", Case.Insensitive, "The Phase 3 receipt is never an output of the rehearsal.");
    }

    [Fact]
    public void TheStepsRunInOrderAndThePreflightAndLocalDbComeFirst()
    {
        var code = CodeOnly(ReadScript());

        var markers = new[]
        {
            "$preflightPath, '-Ports', '5180,5115,7028,5199'",
            "Invoke-Native 'sqllocaldb' @('start', 'MSSQLLocalDB')",
            "$buildExit = Invoke-Native 'dotnet' @('build', $project",
            "Invoke-Step 'restore and fingerprint'",
            "Invoke-Step 'schema script'",
            "Invoke-Step 'schema'",
            "Invoke-Step 'manager'",
            "Invoke-Step 'dry run' {",
            "Invoke-Step 'import' {",
            "Invoke-Step 'reconciliation'",
        };
        var positions = markers.Select(marker => (marker, at: code.IndexOf(marker, StringComparison.Ordinal))).ToList();
        foreach (var (marker, at) in positions)
        {
            at.ShouldBeGreaterThanOrEqualTo(0, $"The script has no '{marker}'.");
        }

        positions.Select(static item => item.at).ShouldBe(positions.Select(static item => item.at).Order().ToList(), "The steps must run in this order.");
        code.IndexOf("$managerValues = Read-ManagerFile", StringComparison.Ordinal).ShouldBeLessThan(code.IndexOf("Invoke-Step 'restore and fingerprint'", StringComparison.Ordinal), "A missing Manager key stops the run before anything is dropped.");
        code.IndexOf("'rehearsal-reset'", StringComparison.Ordinal).ShouldBeLessThan(code.IndexOf(SqlcmdLine, StringComparison.Ordinal), "The empty database is made before the script runs.");
    }

    [Fact]
    public void TheInterruptedRunStopsResumesAndReconciles()
    {
        var code = CodeOnly(ReadScript());

        ParameterNames(ReadScript()).ShouldBe(["StopAfterOrders"]);
        code.ShouldContain("$PSBoundParameters.ContainsKey('StopAfterOrders')", Case.Sensitive);
        var order = new[]
        {
            "Invoke-Step 'dry run' { return (Invoke-Tool @('dry-run')) }",
            "'--stop-after-orders', [string]$StopAfterOrders",
            "Invoke-Step 'dry run (resume)'",
            "Invoke-Step 'import (resume)' { return (Invoke-Tool @('import')) }",
            "Invoke-Step 'reconciliation'",
        };
        var at = -1;
        foreach (var marker in order)
        {
            var next = code.IndexOf(marker, at + 1, StringComparison.Ordinal);
            next.ShouldBeGreaterThan(at, $"'{marker}' must follow the step before it.");
            at = next;
        }

        code.ShouldNotContain("--live", Case.Sensitive, "The rehearsal never goes to a live database.");
        code.ShouldNotContain("Read-Host", Case.Sensitive);
    }

    [Fact]
    public void TheManagerFileIsReadFromTheLocalFolderWithItsThreeKeys()
    {
        var code = CodeOnly(ReadScript());

        code.ShouldContain("$managerFilePath = Join-Path $workFolder 'rehearsal-manager.txt'", Case.Sensitive);
        code.ShouldContain("@('email', 'first-name', 'last-name')", Case.Sensitive);
        code.ShouldContain("The Manager file has no value for the key: $key.", Case.Sensitive);
        code.ShouldContain("--confirm-database ' + $rehearsalDatabase", Case.Sensitive);
        code.ShouldContain("tools/Csps.BootstrapManager", Case.Sensitive);
    }

    [Fact]
    public void TheConnectionIsSetOnlyOnTheChildProcess()
    {
        var code = CodeOnly(ReadScript());

        code.ShouldNotContain("SetEnvironmentVariable", Case.Insensitive);
        code.ShouldNotContain("[Environment]::", Case.Sensitive);
        EnvironmentAssignment().IsMatch(code).ShouldBeFalse("No environment variable is set on this process: only on the child's start info.");
        Regex.Count(code, @"EnvironmentVariables\['CSPS_BOOTSTRAP_CONNECTION'\]", RegexOptions.CultureInvariant).ShouldBe(1);
        code.ShouldContain("$start.EnvironmentVariables['CSPS_BOOTSTRAP_CONNECTION'] = $rehearsalConnection", Case.Sensitive);
        code.ShouldContain("$start.EnvironmentVariables['DOTNET_ENVIRONMENT'] = 'Development'", Case.Sensitive);
    }

    [Theory]
    [InlineData("$env:CSPS_BOOTSTRAP_CONNECTION = 'x'", true)]
    [InlineData("$Env:X += 'y'", true)]
    [InlineData("$start.EnvironmentVariables['X'] = 'x'", false)]
    [InlineData("if ($env:PATH -eq 'x') {}", false)]
    public void TheEnvironmentScannerFindsAnAssignment(string line, bool found) => EnvironmentAssignment().IsMatch(line).ShouldBe(found);

    [Fact]
    public void TheManagerValuesAreNeverPrinted()
    {
        var code = CodeOnly(ReadScript());

        foreach (var line in Lines(code).Select(static line => line.Trim()))
        {
            if (Printing().IsMatch(line))
            {
                line.ShouldNotContain("$managerValues", Case.Sensitive, $"A line that prints must not use the Manager values: {line}");
                line.ShouldNotContain("$found", Case.Sensitive, $"A line that prints must not use the file values: {line}");
                line.ShouldNotContain("$hidden", Case.Sensitive);
            }
        }

        code.ShouldContain("Write-Host 'Manager seeded'", Case.Sensitive);
        code.ShouldContain("$start.RedirectStandardOutput = $true", Case.Sensitive);
        code.ShouldContain("$start.RedirectStandardError = $true", Case.Sensitive);
        code.ShouldContain("$start.RedirectStandardInput = $true", Case.Sensitive);

        var success = code.IndexOf("if ($childExit -eq 0)", StringComparison.Ordinal);
        var redact = code.IndexOf("[regex]::Replace($childText", StringComparison.Ordinal);
        var show = code.IndexOf("Write-Host $childText.Trim()", StringComparison.Ordinal);
        success.ShouldBeGreaterThan(0);
        redact.ShouldBeGreaterThan(success, "On success the child text is dropped before anything is printed.");
        show.ShouldBeGreaterThan(redact, "The three values are hidden before the child text is shown.");
        code.Substring(success, redact - success).ShouldContain("return 0", Case.Sensitive);
    }

    [Theory]
    [InlineData("Write-Host $managerValues['email']", true)]
    [InlineData("[Console]::Error.WriteLine($found['x'])", true)]
    [InlineData("Write-Output $childText", true)]
    [InlineData("$start.Arguments = 'run ' + $managerValues['email']", false)]
    public void ThePrintingScannerFindsAPrintingLine(string line, bool printing) => Printing().IsMatch(line).ShouldBe(printing);

    [Fact]
    public void EveryStepIsTimedAndTheTimesAreSavedUnderTheLocalFolder()
    {
        var code = CodeOnly(ReadScript());

        code.ShouldContain("[System.Diagnostics.Stopwatch]::StartNew()", Case.Sensitive);
        foreach (var step in new[] { "restore and fingerprint", "schema", "dry run", "import", "reconciliation" })
        {
            code.ShouldContain($"Invoke-Step '{step}'", Case.Sensitive, $"The D-26 step '{step}' must be timed.");
        }

        code.ShouldContain("'Step', 'Seconds', 'Exit code'", Case.Sensitive);
        code.ShouldContain("$timedFilePath = Join-Path $workFolder ('rehearsal-'", Case.Sensitive);
        code.ShouldContain("'Z.txt'", Case.Sensitive);
        Regex.Matches(code, @"WriteAllText\(([^,]+),", RegexOptions.CultureInvariant).Select(static match => match.Groups[1].Value.Trim()).ShouldBe(["$timedFilePath"]);
        code.ShouldContain("exit $exitCode", Case.Sensitive);
    }

    [Fact]
    public void TheScriptWritesOnlyUnderTheLocalFolderAndReadsNoInput()
    {
        var code = CodeOnly(ReadScript());

        foreach (var banned in new[] { "Out-File", "Set-Content", "Add-Content", "Read-Host", "[Console]::In", "[Console]::ReadLine", "ReadKey", "$input", "Get-Clipboard", "Invoke-WebRequest", "Invoke-RestMethod", "Remove-Item", "git " })
        {
            code.ShouldNotContain(banned, Case.Sensitive, $"The script must not use '{banned}'.");
        }

        Regex.IsMatch(code, @"(?<![-=<>])>{1,2}(?![=>])\s*[$'""A-Za-z]", RegexOptions.CultureInvariant).ShouldBeFalse("No output redirection to a file.");
        Regex.Matches(code, @"New-Item[^\n]*", RegexOptions.CultureInvariant).Select(static match => match.Value.Trim()).ShouldBe(["New-Item -ItemType Directory -Path $workFolder)"]);
        code.ShouldContain("must not be a link", Case.Sensitive);
        code.ShouldContain("ReparsePoint", Case.Sensitive);
    }

    [Fact]
    public void TheScriptIsPlainAsciiForWindowsPowerShellFiveOne()
    {
        var script = ReadScript();

        script.Any(static character => character > 127).ShouldBeFalse("A script without a byte order mark is read as ANSI by Windows PowerShell 5.1: use ASCII only (and no long dash).");
        var code = CodeOnly(script);
        code.ShouldNotContain("??", Case.Sensitive, "The null-coalescing operator needs PowerShell 7.");
        code.ShouldNotContain("?.", Case.Sensitive, "The null-conditional operator needs PowerShell 7.");
        code.ShouldNotContain("ForEach-Object -Parallel", Case.Sensitive);
    }

    [Fact]
    public void TheScriptNeverAssignsItsParameter()
    {
        var code = CodeOnly(ReadScript());

        Regex.IsMatch(code, @"\$StopAfterOrders\s*[-+*/]?=(?!=)", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant).ShouldBeFalse("A parameter is never assigned.");
        VariableNames(code).Where(static name => string.Equals(name, "StopAfterOrders", StringComparison.OrdinalIgnoreCase) && !string.Equals(name, "StopAfterOrders", StringComparison.Ordinal)).ShouldBeEmpty("PowerShell names ignore case: spell the parameter the same way everywhere.");
    }

    [Fact]
    public void TheScriptHoldsNoSecretOrPrivateValue()
    {
        var script = ReadScript();

        MarkdownDoc.PrivateDetailsIn(script.Replace(@"Server=(localdb)\MSSQLLocalDB;Database=CSPS_Rehearsal;Integrated Security=true", string.Empty).Replace(@"""(localdb)\MSSQLLocalDB""", string.Empty).Replace(@"C:\Work\dev-tools\preflight.ps1", string.Empty).Replace("(localdb)\\MSSQLLocalDB", string.Empty))
            .ShouldBeEmpty("No email, user path, server or host in the script.");
        Regex.IsMatch(script, @"\b(password|pwd)\s*=", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant).ShouldBeFalse();
    }

    private static string ReadScript()
    {
        var path = RepoRoot.PathOf(ScriptPath);
        File.Exists(path).ShouldBeTrue($"{ScriptPath} is missing.");
        return File.ReadAllText(path).ReplaceLineEndings("\n");
    }

    // The help block and comment lines describe the rules in words; only the code is judged.
    private static string CodeOnly(string script)
    {
        var withoutHelp = HelpBlock().Replace(script, string.Empty);
        return string.Join('\n', Lines(withoutHelp).Where(static line => !line.TrimStart().StartsWith('#')));
    }

    private static string[] Lines(string text) => text.ReplaceLineEndings("\n").Split('\n');

    private static List<string> DatabaseNames(string text) =>
        DatabaseName().Matches(text).Select(static match => match.Value).ToList();

    private static List<string> ParameterNames(string script)
    {
        var block = ParamSection().Match(CodeOnly(script));
        block.Success.ShouldBeTrue("The script has no param() block.");
        return ParameterName().Matches(block.Groups["body"].Value).Select(static match => match.Groups["name"].Value).ToList();
    }

    private static List<string> VariableNames(string code) =>
        Variable().Matches(code).Select(static match => match.Groups["name"].Value).ToList();

    [GeneratedRegex(@"<#.*?#>", RegexOptions.Singleline | RegexOptions.CultureInvariant)]
    private static partial Regex HelpBlock();

    // A database name: CSPS_ and a word, other than the connection variable of the bootstrap command.
    [GeneratedRegex(@"\bCSPS_(?!BOOTSTRAP_CONNECTION\b)[A-Za-z0-9_]+", RegexOptions.CultureInvariant)]
    private static partial Regex DatabaseName();

    // A line that starts a sqlcmd call, directly, through the call operator or through the native runner.
    [GeneratedRegex(@"^(?:&\s*)?(?:sqlcmd\b|Invoke-Native\s+'sqlcmd')", RegexOptions.CultureInvariant)]
    private static partial Regex SqlcmdCall();

    [GeneratedRegex(@"\$env:\w+\s*[-+*/]?=(?!=)", RegexOptions.CultureInvariant | RegexOptions.IgnoreCase)]
    private static partial Regex EnvironmentAssignment();

    [GeneratedRegex(@"\b(?:Write-Host|Write-Output|Write-Error|Write-Warning|Write-Verbose|Out-Host)\b|\.WriteLine\(", RegexOptions.CultureInvariant)]
    private static partial Regex Printing();

    [GeneratedRegex(@"^param\s*\((?<body>.*?)^\)", RegexOptions.CultureInvariant | RegexOptions.Singleline | RegexOptions.Multiline)]
    private static partial Regex ParamSection();

    [GeneratedRegex(@"\$(?<name>[A-Za-z_]\w*)\s*(?:,|\r?\n|$)", RegexOptions.CultureInvariant | RegexOptions.Multiline)]
    private static partial Regex ParameterName();

    [GeneratedRegex(@"\$(?<name>[A-Za-z_]\w*)", RegexOptions.CultureInvariant)]
    private static partial Regex Variable();
}

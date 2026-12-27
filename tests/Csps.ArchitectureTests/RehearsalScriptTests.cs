using System.Globalization;
using System.Text.RegularExpressions;
using Csps.Application.Auth;
using Csps.Application.Users;

namespace Csps.ArchitectureTests;

/// <summary>
/// Text rules for the legacy rehearsal script (16 D-24 to D-27, D-37; threats T-16-51 to T-16-54). The script is never run here, because it restores the
/// real backup. The rules read its text: it names only the rehearsal database and the legacy restore, runs one fixed sqlcmd line over the generated
/// script file, restores through its own receipt, hands the Manager values only to a child process's start info, prints none of them, never reads the
/// Admins file, reads one prompt after the preflight and times each step.
/// </summary>
public sealed partial class RehearsalScriptTests
{
    private const string ScriptPath = "tools/scripts/Invoke-LegacyRehearsal.ps1";
    private const string RestoreScriptPath = "tools/scripts/Restore-LegacyReceipt.ps1";
    private const string SqlcmdLine = "return (Invoke-Native 'sqlcmd' @('-S', '(localdb)\\MSSQLLocalDB', '-d', 'CSPS_Rehearsal', '-b', '-I', '-i', $schemaPath))";
    private const string SqlcmdCheckLine = "if ($null -eq (Get-Command sqlcmd -ErrorAction SilentlyContinue)) {";
    private const string SqlcmdStopLine = "Stop-Script 'sqlcmd was not found. Install the SQL Server command-line tools, then run this again.'";
    private const string PreflightClosingLine = "Write-Host 'Read the preflight lines above. If another project is busy, press Ctrl+C now and wait. Nothing has been changed yet.'";
    private const string PromptLine = "[void](Read-Host 'Press Enter to start the rehearsal, or Ctrl+C to stop')";
    private const string GitReaderLine = "function Invoke-GitRead([string[]]$arguments) {";
    private const string GitCallLine = "$lines = @(& git @arguments)";
    private const string GitHeadLine = "$head = Invoke-GitRead @('rev-parse', 'HEAD')";
    private const string GitStatusLine = "$status = Invoke-GitRead @('--no-optional-locks', 'status', '--porcelain')";
    private const string GitUnknownLine = "return 'Commit: unknown (git could not be read)'";
    private const string GitHelpSentence = "git is read only: rev-parse HEAD and status --porcelain, for the commit line. The status call uses --no-optional-locks, so git writes nothing.";
    private const string AutoCloseHelpSentence = "A later restore with -Replace needs the switch again. It turns the auto close setting off first, so an idle restore is never closed and reopened. If the restore is already read-only with auto close still on, it changes nothing and says to restore again. .EXAMPLE";
    private const string RehearsalName = "CSPS_Rehearsal";
    private const string WorkFolderLine = "[void](New-Item -ItemType Directory -Path $workFolder)";
    private const string PreflightLine = "[void](Invoke-Native 'powershell' @('-NoProfile', '-ExecutionPolicy', 'Bypass', '-File', $preflightPath, '-Ports', '5180,5115,7028,5199'))";
    private const string FlagsCommandLine = "$flags.CommandText = 'SELECT is_read_only, is_auto_close_on FROM master.sys.databases WHERE name = N''CSPS_Legacy_Restore'';'";
    private const string AutoCloseOnReadOnlySentence = "CSPS_Legacy_Restore is read-only and its auto close setting is still on. A read-only database cannot turn that setting off, so it was left as it is. Restore it again from the backup with -Replace and -MakeReadOnly.";
    private const string AutoCloseFailedStart = "The auto close setting of CSPS_Legacy_Restore could not be turned off, so it was not marked read-only: ";
    private const string AutoCloseFailedEnd = " Run the script with -MakeReadOnly on its own to try again.";

    private const string AdminsPathLine = "$adminsFilePath = Join-Path $workFolder 'rehearsal-admins.txt'";
    private const string AdminsThereLine = "if (-not (Test-Path -LiteralPath $adminsFilePath -PathType Leaf)) {";
    private const string AdminsMissingLine = @"Stop-Script 'The Admins file was not found: _local\legacy-migration\rehearsal-admins.txt. Create it as the rehearsal guide says.'";
    private const string AdminsCheckLine = "$adminsCheckExit = Invoke-Tool @('rehearsal-admins', '--dry-run')";
    private const string AdminsRefusedLine = "Stop-Script \"The Admins file was refused (exit code $adminsCheckExit). Nothing was dropped.\"";
    private const string AdminsAddLine = "return (Invoke-Tool @('rehearsal-admins'))";
    private const string ManagerReadLine = "foreach ($line in [System.IO.File]::ReadAllLines($managerFilePath)) {";

    private static readonly string[] ManagerFlags = ["--email", "--first-name", "--last-name"];

    // The only code lines that may name the Admins file or its command.
    private static readonly string[] AdminsLines = [AdminsPathLine, AdminsThereLine, AdminsMissingLine, AdminsCheckLine, AdminsAddLine];

    // A call that changes a file, a service or a database, or starts a program.
    private static readonly string[] StateChangeTokens =
    [
        "New-Item",
        "Copy-Item",
        "Move-Item",
        "Rename-Item",
        "Invoke-Native",
        "Invoke-Tool",
        "Invoke-Step",
        "Invoke-BootstrapManager",
        "Save-Timings",
        "WriteAllText",
        "Start-Process",
        "]::CreateDirectory",
        "]::Copy(",
        "]::Move(",
        "]::Delete(",
        "]::AppendAllText",
        "]::AppendAllLines",
        "]::WriteAllLines",
        "Process]::Start",
    ];

    // The short names PowerShell gives the same calls and the LocalDB tool, looked for where a command starts, so a word in a text does not count.
    private const string ShortNames = "mkdir|md|ni|cp|copy|cpi|mv|move|mi|ren|rni|rm|ri|rd|rmdir|del|erase|sc|ac|clc|kill|spps|start|saps|sqllocaldb";

    private static readonly Regex StateChangeAlias = new(
        $@"(?:(?:^|[|;({{=]|\b(?:return|throw)\s)\s*(?:{ShortNames})(?:\.exe)?|&\s*['""]?(?:{ShortNames})(?:\.exe)?['""]?)(?=[\s;)|}}]|$)",
        RegexOptions.CultureInvariant | RegexOptions.IgnoreCase,
        TimeSpan.FromSeconds(2));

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

    [Theory]
    [InlineData("$e['CSPS_BOOTSTRAP_CONNECTION'] = 1")]
    [InlineData("$e['CSPS_BOOTSTRAP_EMAIL'] = 1")]
    [InlineData("$e['CSPS_BOOTSTRAP_FIRST_NAME'] = 1")]
    [InlineData("$e['CSPS_BOOTSTRAP_LAST_NAME'] = 1")]
    public void TheDatabaseScannerIgnoresTheBootstrapVariables(string line) => DatabaseNames(line).ShouldBeEmpty();

    [Fact]
    public void TheOnlySqlcmdLinesAreTheCheckItsStopSentenceAndTheOneCallOverTheGeneratedScript()
    {
        var code = CodeOnly(ReadScript());

        LinesNamingSqlcmd(code).ShouldBe([SqlcmdCheckLine, SqlcmdStopLine, SqlcmdLine], "sqlcmd is named in three lines only, and runs once, on the generated script file (16 D-37, D-93).");

        code.ShouldContain("$schemaPath = Join-Path $workFolder 'rehearsal-schema.sql'", Case.Sensitive);
        code.ShouldContain("$workFolder = Join-Path $localRoot 'legacy-migration'", Case.Sensitive);
        code.ShouldContain("'--idempotent'", Case.Sensitive);
        code.ShouldContain("'--output', $schemaPath", Case.Sensitive);
    }

    [Theory]
    [InlineData("$x = sqlcmd -S x")]
    [InlineData("(sqlcmd -S x)")]
    [InlineData("Start-Process sqlcmd")]
    [InlineData("Invoke-Native \"sqlcmd\" @('-Q')")]
    [InlineData("Invoke-Native 'sqlcmd.exe' @('-Q')")]
    [InlineData("sqlcmd -S x")]
    [InlineData("& SqlCmd -S x")]
    [InlineData("Invoke-Sqlcmd -Query x")]
    public void TheSqlcmdScannerFindsEveryLineThatNamesIt(string line) => LinesNamingSqlcmd(line).ShouldBe([line]);

    [Fact]
    public void TheSqlcmdScannerIgnoresALineWithoutTheWord() => LinesNamingSqlcmd("Invoke-Native 'dotnet' @('build')").ShouldBeEmpty();

    [Fact]
    public void EveryDatabaseNamedByASwitchOrAConnectionKeyIsTheRehearsalDatabase()
    {
        var code = CodeOnly(ReadScript());

        var found = DatabaseValues(code);

        found.ShouldContain(RehearsalName);
        found.Count.ShouldBeGreaterThanOrEqualTo(2, "Both the sqlcmd database switch and the child's connection name the database.");
        found.ShouldAllBe(static name => name == RehearsalName, "Every -d value and every Database= or Initial Catalog= value is the rehearsal database.");
    }

    [Theory]
    [InlineData("sqlcmd -d master -b", "master")]
    [InlineData("@('-S', 'x', '-d', 'tempdb', '-b')", "tempdb")]
    [InlineData("'Server=x;Database=tempdb;'", "tempdb")]
    [InlineData("'Server=x;Initial Catalog=msdb;'", "msdb")]
    [InlineData("sqlcmd -d CSPS_Dev", "CSPS_Dev")]
    public void TheDatabaseValueScannerFlagsAForeignName(string line, string expected) => DatabaseValues(line).ShouldBe([expected]);

    [Theory]
    [InlineData("sqlcmd -d CSPS_Rehearsal -b")]
    [InlineData("'Server=(localdb)\\MSSQLLocalDB;Database=CSPS_Rehearsal;Integrated Security=true'")]
    [InlineData("@('-S', 'x', '-d', 'CSPS_Rehearsal', '-b')")]
    public void TheDatabaseValueScannerPassesTheRehearsalName(string line) => DatabaseValues(line).ShouldAllBe(static name => name == RehearsalName);

    [Fact]
    public void TheDatabaseValueScannerIgnoresOtherDashLettersAndWords()
    {
        DatabaseValues("dotnet build -nologo -v q").ShouldBeEmpty();
        DatabaseValues("$a = 'Database'").ShouldBeEmpty();
        DatabaseValues("-dryrun x").ShouldBeEmpty();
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
    public void TheStepsRunInOrderAndThePreflightAndThePromptAndLocalDbComeFirst()
    {
        var code = CodeOnly(ReadScript());

        var markers = new[]
        {
            "$preflightPath, '-Ports', '5180,5115,7028,5199'",
            PreflightClosingLine,
            PromptLine,
            "$runWatch.Restart()",
            "$commitLine = Get-CommitLine",
            "Write-Host $commitLine",
            "Invoke-Native 'sqllocaldb' @('start', 'MSSQLLocalDB')",
            "$buildExit = Invoke-Native 'dotnet' @('build', $project",
            AdminsCheckLine,
            "Invoke-Step 'restore and fingerprint'",
            "Invoke-Step 'schema script'",
            "Invoke-Step 'schema'",
            "Invoke-Step 'manager'",
            "Invoke-Step 'admins' {",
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
    }

    [Fact]
    public void AMissingOrRefusedAdminsFileStopsTheScriptBeforeAnythingIsDropped()
    {
        var code = CodeOnly(ReadScript());
        var lines = Lines(code).Select(static line => line.Trim()).ToList();

        var missing = lines.IndexOf(AdminsThereLine);
        missing.ShouldBeGreaterThan(lines.IndexOf("$managerValues = Read-ManagerFile"), "The script looks for the Admins file next to the Manager file check (17 D-35).");
        lines[missing + 1].ShouldBe(AdminsMissingLine);
        missing.ShouldBeLessThan(lines.IndexOf(PromptLine), "A missing file stops the script before the prompt.");

        var check = lines.IndexOf(AdminsCheckLine);
        check.ShouldBeGreaterThan(lines.IndexOf("$buildExit = Invoke-Native 'dotnet' @('build', $project, '-nologo', '-v', 'q')"), "The tool is built before it checks the file.");
        lines[(check + 1)..(check + 3)].ShouldBe(["if ($adminsCheckExit -ne 0) {", AdminsRefusedLine]);
        check.ShouldBeLessThan(lines.IndexOf("Invoke-Step 'restore and fingerprint' {"), "A refused file stops the script before the first step that drops anything.");
    }

    [Fact]
    public void TheAdminsStepCallsOnlyTheVerbAndRunsInBothKindsOfRun()
    {
        var code = CodeOnly(ReadScript());
        var lines = Lines(code);

        var step = Array.IndexOf(lines, "Invoke-Step 'admins' {");
        step.ShouldBeGreaterThan(Array.IndexOf(lines, "Invoke-Step 'manager' {"), "The Admins come after the Manager.");
        BlockOf(lines, step).Select(static line => line.Trim()).ShouldBe([AdminsAddLine], "The step passes no path, no name and no email.");
        step.ShouldBeLessThan(Array.IndexOf(lines, "if ($PSBoundParameters.ContainsKey('StopAfterOrders')) {"), "The step is not inside the branch for one kind of run.");
    }

    [Fact]
    public void TheScriptNeverReadsTheAdminsFile()
    {
        var code = CodeOnly(ReadScript());

        LinesNamingTheAdminsFile(code).ShouldBe(AdminsLines, ignoreOrder: false, customMessage: "Only these lines may name the Admins file, and none of them reads it.");
        LinesReadingAFile(code).ShouldBe([ManagerReadLine], "The Manager file is the only file the script reads.");
        Regex.Replace(HelpBlock().Match(ReadScript()).Value, @"\s+", " ").ShouldContain("The Admins file is never read here.", Case.Sensitive);
    }

    [Theory]
    [InlineData("$x = [System.IO.File]::ReadAllText($adminsFilePath)")]
    [InlineData("$x = Get-Content $ADMINSFILEPATH")]
    [InlineData("$x = $adminsFilePath")]
    [InlineData("Write-Host (Join-Path $workFolder 'Rehearsal-Admins.txt')")]
    [InlineData("return (Invoke-Tool @('rehearsal-admins', $email))")]
    public void TheAdminsScannerFindsEveryLineThatNamesTheFileOrTheCommand(string line) => LinesNamingTheAdminsFile(line).ShouldBe([line]);

    [Theory]
    [InlineData("$x = Get-Content $y")]
    [InlineData("$x = gc $y")]
    [InlineData("$x = (cat $y)")]
    [InlineData("type $y")]
    [InlineData("Select-String -Path $y -Pattern z")]
    [InlineData("$x = Import-Csv $y")]
    [InlineData("$x = [System.IO.File]::ReadAllText($y)")]
    [InlineData("$x = [IO.File]::ReadLines($y)")]
    [InlineData("$x = [System.IO.File]::OpenRead($y)")]
    [InlineData("$x = [System.IO.File]::Open($y, 'Open')")]
    [InlineData("$x = New-Object System.IO.StreamReader($y)")]
    [InlineData("$x = [System.IO.StreamReader]::new($y)")]
    public void TheFileReadScannerFindsEveryRead(string line) => LinesReadingAFile(line).ShouldBe([line]);

    [Theory]
    [InlineData(AdminsThereLine)]
    [InlineData(AdminsMissingLine)]
    [InlineData("$outputTask = $process.StandardOutput.ReadToEndAsync()")]
    [InlineData("$type = 'content'")]
    public void TheFileReadScannerIgnoresALineThatReadsNoFile(string line) => LinesReadingAFile(line).ShouldBeEmpty();

    [Fact]
    public void TheManagerFileIsReadFromTheLocalFolderWithItsThreeKeys()
    {
        var code = CodeOnly(ReadScript());

        code.ShouldContain("$managerFilePath = Join-Path $workFolder 'rehearsal-manager.txt'", Case.Sensitive);
        code.ShouldContain("@('email', 'first-name', 'last-name')", Case.Sensitive);
        code.ShouldContain("The Manager file has no value for the key: $key.", Case.Sensitive);
        var body = FunctionBody(code, "function Read-ManagerFile {");
        body.ShouldContain("if ($found['email'].Length -gt " + SignInRequestValidator.EmailMaxLength.ToString(CultureInfo.InvariantCulture) + " -or $found['email'] -cnotmatch '" + BootstrapManagerCommandValidator.PlainEmailPattern.Replace("'", "''", StringComparison.Ordinal) + "') {", Case.Sensitive, "The script and the bootstrap command accept the same addresses.");
        body.ShouldContain("if ($found[$key].Length -gt " + BootstrapManagerCommandValidator.NameMaxLength.ToString(CultureInfo.InvariantCulture) + ") {", Case.Sensitive);
        body.ShouldContain(@"if ($found[$key] -match '[,;:""''\u2018\u2019\u201C\u201D]$') {", Case.Sensitive);
        body.ShouldContain("if ($found[$key] -match '[<>]') {", Case.Sensitive);
        body.ShouldContain("Stop-Script \"The Manager file still has an angle bracket in the key: $key. Nothing was dropped.\"", Case.Sensitive);
        body.IndexOf("angle bracket", StringComparison.Ordinal).ShouldBeLessThan(body.IndexOf("is not a plain address", StringComparison.Ordinal), "A placeholder email is named as one.");
        foreach (var sentence in new[] { "angle bracket", "is not a plain address", "is longer than", "extra punctuation" })
        {
            var at = body.IndexOf(sentence, StringComparison.Ordinal);
            at.ShouldBeGreaterThan(0, $"The script says '{sentence}'.");
            at.ShouldBeLessThan(body.IndexOf("return $found", StringComparison.Ordinal), "The values are checked before the script goes on.");
        }

        code.ShouldContain("--confirm-database ' + $rehearsalDatabase", Case.Sensitive);
        code.ShouldContain("tools/Csps.BootstrapManager", Case.Sensitive);
        code.ShouldNotContain("cannot be used as an argument", Case.Sensitive, "No Manager value is an argument, so nothing is refused for being one.");
    }

    [Fact]
    public void TheConnectionAndTheManagerValuesAreSetOnlyOnTheChildProcess()
    {
        var code = CodeOnly(ReadScript());

        code.ShouldNotContain("SetEnvironmentVariable", Case.Insensitive);
        code.ShouldNotContain("[Environment]::", Case.Sensitive);
        EnvironmentAssignment().IsMatch(code).ShouldBeFalse("No environment variable is set on this process: only on the child's start info.");
        Regex.Count(code, @"EnvironmentVariables\['CSPS_BOOTSTRAP_CONNECTION'\]", RegexOptions.CultureInvariant).ShouldBe(1);
        code.ShouldContain("$start.EnvironmentVariables['CSPS_BOOTSTRAP_CONNECTION'] = $rehearsalConnection", Case.Sensitive);
        code.ShouldContain("$start.EnvironmentVariables['DOTNET_ENVIRONMENT'] = 'Development'", Case.Sensitive);

        foreach (var (variable, key) in new[] { ("CSPS_BOOTSTRAP_EMAIL", "email"), ("CSPS_BOOTSTRAP_FIRST_NAME", "first-name"), ("CSPS_BOOTSTRAP_LAST_NAME", "last-name") })
        {
            Regex.Count(code, $@"EnvironmentVariables\['{variable}'\]", RegexOptions.CultureInvariant).ShouldBe(1, $"{variable} is set once on the start info.");
            code.ShouldContain($"$start.EnvironmentVariables['{variable}'] = $managerValues['{key}']", Case.Sensitive);
        }
    }

    [Fact]
    public void TheChildsCommandLineHoldsNoManagerValueAndNoManagerFlag()
    {
        var code = CodeOnly(ReadScript());
        var arguments = Lines(code).Select(static line => line.Trim()).Where(static line => line.StartsWith("$start.Arguments", StringComparison.Ordinal)).ToList();

        arguments.ShouldBe(["$start.Arguments = 'run --no-build --project tools/Csps.BootstrapManager -- --confirm-database ' + $rehearsalDatabase + ' --public-base-url ' + $localSiteAddress"]);
        arguments.ShouldAllBe(static line => !line.Contains("$managerValues", StringComparison.Ordinal) && !line.Contains("$found", StringComparison.Ordinal));
        Lines(code).Where(NamesAManagerFlag).ShouldBeEmpty("The child's command line never carries --email, --first-name or --last-name.");

        Lines(code).Where(static line => line.Contains("$managerValues[", StringComparison.Ordinal) && !line.Contains("EnvironmentVariables[", StringComparison.Ordinal) && !line.TrimStart().StartsWith("foreach ($hidden in", StringComparison.Ordinal))
            .ShouldBeEmpty("A Manager value is used only on the start info and in the redaction list.");
    }

    [Theory]
    [InlineData("$start.Arguments = 'run -- --email \"' + $managerValues['email'] + '\"'", true)]
    [InlineData("$start.Arguments = 'run -- --first-name x'", true)]
    [InlineData("$start.Arguments = 'run -- --last-name x'", true)]
    [InlineData("$start.Arguments = 'run -- --confirm-database x'", false)]
    public void TheManagerFlagScannerFindsAFlag(string line, bool found) => NamesAManagerFlag(line).ShouldBe(found);

    [Fact]
    public void TheScriptWaitsForEnterOnceAfterThePreflightAndTheWaitIsNotInTheTotal()
    {
        var script = ReadScript();
        var code = CodeOnly(script);

        Lines(code).Select(static line => line.Trim()).Where(static line => line.Contains("Read-Host", StringComparison.Ordinal)).ShouldBe([PromptLine], "The one prompt is the only input read.");
        var closing = code.IndexOf(PreflightClosingLine, StringComparison.Ordinal);
        var prompt = code.IndexOf(PromptLine, StringComparison.Ordinal);
        var restart = code.IndexOf("$runWatch.Restart()", StringComparison.Ordinal);
        var localDb = code.IndexOf("Invoke-Native 'sqllocaldb'", StringComparison.Ordinal);
        closing.ShouldBeGreaterThan(0);
        prompt.ShouldBeGreaterThan(closing, "The prompt comes after the preflight and its closing line.");
        restart.ShouldBeGreaterThan(prompt, "The run stopwatch restarts after the owner answers.");
        localDb.ShouldBeGreaterThan(restart, "Nothing is changed before the owner answers.");
        Regex.Count(code, @"\$runWatch\.Restart\(\)", RegexOptions.CultureInvariant).ShouldBe(1);
        HelpBlock().Match(script).Value.ShouldNotContain("reads no input", Case.Insensitive);
        HelpBlock().Match(script).Value.ShouldContain("press Enter", Case.Sensitive);
    }

    [Fact]
    public void EveryNativeCallClearsTheExitCodeFirstAndFailsWhenItStaysEmpty()
    {
        var code = CodeOnly(ReadScript());

        foreach (var (name, call) in new[] { ("function Invoke-Native(", "& $file @arguments | Out-Host"), (GitReaderLine, GitCallLine) })
        {
            var start = code.IndexOf(name, StringComparison.Ordinal);
            start.ShouldBeGreaterThanOrEqualTo(0, $"The script has no '{name}'.");
            var body = code[start..code.IndexOf("\n}\n", start, StringComparison.Ordinal)];
            var clear = body.IndexOf("$global:LASTEXITCODE = $null", StringComparison.Ordinal);
            var run = body.IndexOf(call, StringComparison.Ordinal);
            var empty = body.IndexOf("if ($null -eq $global:LASTEXITCODE)", StringComparison.Ordinal);
            clear.ShouldBeGreaterThanOrEqualTo(0, $"{name} clears the exit code.");
            run.ShouldBeGreaterThan(clear, $"{name} clears the exit code before the call.");
            empty.ShouldBeGreaterThan(run, $"{name} checks for an empty exit code after the call.");
            body.ShouldContain("$ErrorActionPreference = 'Continue'", Case.Sensitive, $"{name} runs under the same error setting as every native call.");
        }

        var nativeFunction = code[code.IndexOf("function Invoke-Native(", StringComparison.Ordinal)..];
        nativeFunction[..nativeFunction.IndexOf("\n}\n", StringComparison.Ordinal)].ShouldContain("return 1", Case.Sensitive, "A program that cannot start fails.");
    }

    [Fact]
    public void TheCallOperatorIsUsedOnlyByTheTwoNativeRunnersAndTheStepRunner()
    {
        var code = CodeOnly(ReadScript());

        Lines(code).Select(static line => line.Trim()).Where(static line => CallOperator().IsMatch(line))
            .ShouldBe(["& $file @arguments | Out-Host", GitCallLine, "$result = @(& $action)"], "Every program is started by Invoke-Native or the git reader.");
    }

    [Fact]
    public void GitRunsReadOnlyInTwoPinnedCallsThroughOneReader()
    {
        var script = ReadScript();
        var code = CodeOnly(script);

        LinesNamingGit(code).ShouldBe([GitReaderLine, GitCallLine, GitHeadLine, GitStatusLine, GitUnknownLine], "git is read-only: rev-parse HEAD and status --porcelain with --no-optional-locks, through one reader (16 D-103).");
        Regex.Replace(HelpBlock().Match(script).Value, @"\s+", " ").ShouldContain(GitHelpSentence, Case.Sensitive);
        Regex.IsMatch(code, @"(?<![\w-])git\s+(?:add|commit|push|pull|checkout|reset|clean|stash|rm|merge|rebase|config|tag|branch|fetch|clone|apply)\b", RegexOptions.CultureInvariant | RegexOptions.IgnoreCase).ShouldBeFalse();
    }

    [Theory]
    [InlineData("git status")]
    [InlineData("$x = Invoke-GitRead @('log')")]
    [InlineData("& GIT push")]
    [InlineData("Start-Process 'git.exe'")]
    public void TheGitScannerFindsEveryLineThatNamesIt(string line) => LinesNamingGit(line).ShouldBe([line]);

    [Fact]
    public void TheCommitLineIsBuiltOnceFromTwoReadsPrintedAndFirstInTheTimeTable()
    {
        var code = CodeOnly(ReadScript());

        Regex.Count(code, @"\$commitLine = Get-CommitLine", RegexOptions.CultureInvariant).ShouldBe(1);
        code.IndexOf("$commitLine = Get-CommitLine", StringComparison.Ordinal).ShouldBeLessThan(code.IndexOf("$buildExit = Invoke-Native", StringComparison.Ordinal), "The commit line is built before the builds.");
        code.IndexOf("Write-Host $commitLine", StringComparison.Ordinal).ShouldBeLessThan(code.IndexOf("Invoke-Step 'restore and fingerprint'", StringComparison.Ordinal), "The commit line is printed before the first step.");
        code.IndexOf("$lines.Add($commitLine)", StringComparison.Ordinal).ShouldBeGreaterThan(0);
        code.IndexOf("$lines.Add($commitLine)", StringComparison.Ordinal).ShouldBeLessThan(code.IndexOf("'Step', 'Seconds', 'Exit code'", StringComparison.Ordinal), "The commit line is the first line of the time table.");
        foreach (var form in new[] { "(working tree clean)", "(working tree has changes)", "Commit: unknown (git could not be read)", "'^[0-9a-f]{40}$'" })
        {
            code.ShouldContain(form, Case.Sensitive);
        }

        Lines(code).Where(static line => line.Contains("$status", StringComparison.Ordinal) && Printing().IsMatch(line)).ShouldBeEmpty("The status lines hold file names and are never printed.");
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
        foreach (var step in new[] { "restore and fingerprint", "schema", "manager", "admins", "dry run", "import", "reconciliation" })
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
    public void TheScriptWritesOnlyUnderTheLocalFolderAndReadsNoInputExceptTheOnePrompt()
    {
        var code = CodeOnly(ReadScript());

        foreach (var banned in new[] { "Out-File", "Set-Content", "Add-Content", "[Console]::In", "[Console]::ReadLine", "ReadKey", "$input", "Get-Clipboard", "Invoke-WebRequest", "Invoke-RestMethod", "Remove-Item" })
        {
            code.ShouldNotContain(banned, Case.Insensitive, $"The script must not use '{banned}'.");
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

    [Fact]
    public void TheRestoreHasAutoCloseOffBeforeItIsMarkedReadOnlyOnBothPaths()
    {
        var code = CodeOnly(RestoreScriptText());

        ReadOnlyStepProblems(code).ShouldBeEmpty("AUTO_CLOSE is turned off on the legacy restore right before it is marked read-only (16 D-97).");
        Lines(code).Select(static line => line.Trim()).Where(static line => line.Contains("ALTER DATABASE", StringComparison.OrdinalIgnoreCase)).ToList().ShouldBe(
        [
            "$autoClose.CommandText = 'ALTER DATABASE [CSPS_Legacy_Restore] SET AUTO_CLOSE OFF;'",
            "$readOnly.CommandText = 'ALTER DATABASE [CSPS_Legacy_Restore] SET READ_ONLY WITH ROLLBACK IMMEDIATE;'",
            "$drop.CommandText = 'ALTER DATABASE [CSPS_Legacy_Restore] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE [CSPS_Legacy_Restore];'",
        ]);

        var start = code.IndexOf("function Set-RestoreReadOnly(", StringComparison.Ordinal);
        start.ShouldBeGreaterThanOrEqualTo(0);
        var body = code[start..code.IndexOf("\n}\n", start, StringComparison.Ordinal)];
        body.IndexOf("[void]$autoClose.ExecuteNonQuery()", StringComparison.Ordinal).ShouldBeGreaterThan(0);
        body.IndexOf("[void]$autoClose.ExecuteNonQuery()", StringComparison.Ordinal).ShouldBeLessThan(body.IndexOf("[void]$readOnly.ExecuteNonQuery()", StringComparison.Ordinal), "AUTO_CLOSE is turned off before the read-only statement runs, on the same connection.");
        Regex.Count(code, @"^\s*\$autoCloseProblem = Set-RestoreReadOnly \$\w+\s*$", RegexOptions.CultureInvariant | RegexOptions.Multiline).ShouldBe(2, "Both the -MakeReadOnly path and the restore path go through the one function and keep what it returns.");
    }

    [Fact]
    public void TheRestoreReadsAutoCloseFirstAndNeverSendsAnythingToAReadOnlyRestoreWithAutoCloseOn()
    {
        var code = CodeOnly(RestoreScriptText());

        var body = FunctionBody(code, "function Set-RestoreReadOnly(");
        var lines = Lines(body);
        var trimmed = lines.Select(static line => line.Trim()).ToList();
        var read = trimmed.IndexOf(FlagsCommandLine);
        var locked = trimmed.IndexOf("if ($autoCloseOn -and $alreadyReadOnly) {");
        var guarded = trimmed.IndexOf("if ($autoCloseOn) {");
        var readOnly = trimmed.IndexOf("[void]$readOnly.ExecuteNonQuery()");
        read.ShouldBeGreaterThanOrEqualTo(0, "The flags are read with the pinned command.");
        locked.ShouldBeGreaterThan(read, "The locked case is decided after the flags are read.");
        guarded.ShouldBeGreaterThan(locked, "The auto close change comes after the locked case has returned.");
        readOnly.ShouldBeGreaterThan(guarded);
        trimmed[locked + 1].ShouldBe($"return '{AutoCloseOnReadOnlySentence}'", "A read-only restore with auto close on gets the sentence and no statement (16 D-104).");
        BlockOf(lines, locked).Where(static line => line.Contains("ExecuteNonQuery", StringComparison.Ordinal)).ShouldBeEmpty("Nothing is sent in the locked case.");
        BlockOf(lines, guarded).Select(static line => line.Trim()).Count(static line => line == "[void]$autoClose.ExecuteNonQuery()").ShouldBe(1, "The auto close statement is sent only when auto close is on.");
        Regex.Count(body, "ExecuteNonQuery", RegexOptions.CultureInvariant).ShouldBe(2, "The function sends the auto close statement and the read-only statement and nothing else.");
        body.ShouldNotContain("READ_WRITE", Case.Sensitive, "The restore is never unlocked.");

        Regex.Count(code, Regex.Escape(AutoCloseOnReadOnlySentence), RegexOptions.CultureInvariant).ShouldBe(1);
        Lines(code).Count(static line => PartsInOrderOnALine(line, AutoCloseFailedStart, AutoCloseFailedEnd)).ShouldBe(1, "The auto close failure has its own sentence.");
        var sent = trimmed.IndexOf("[void]$autoClose.ExecuteNonQuery()");
        trimmed[(sent + 1)..(sent + 3)].ShouldBe(["}", "catch {"]);
        trimmed[sent + 3].ShouldStartWith("return \"", Case.Sensitive, "A failed auto close change returns its sentence, so the read-only statement is never sent after it.");
        PartsInOrderOnALine(trimmed[sent + 3], AutoCloseFailedStart, AutoCloseFailedEnd).ShouldBeTrue();
        trimmed[readOnly + 1].ShouldBe("return $null", "A restore that was marked read-only has no problem to report.");
    }

    [Fact]
    public void TheRestoreFailureLinesShowTheDatabasesOwnMessage()
    {
        var code = CodeOnly(RestoreScriptText());

        Lines(code).Single(static line => PartsInOrderOnALine(line, AutoCloseFailedStart, AutoCloseFailedEnd))
            .ShouldContain(AutoCloseFailedStart + "$(Get-DatabaseMessage $_)" + AutoCloseFailedEnd, Case.Sensitive);
        Lines(code).Select(static line => line.Trim()).ShouldContain("$readOnlyProblem = Get-DatabaseMessage $_");
        FunctionBody(code, "function Get-DatabaseMessage(").ShouldContain("if ($problem -is [System.Data.SqlClient.Sql" + "Exception]) { return $problem.Message }", Case.Sensitive, "The database's own message comes before the Windows error under it.");
        code.ShouldNotContain("$_.Exception.Message", Case.Insensitive, "PowerShell's own wrapper text is not shown (16 D-111).");
    }

    [Fact]
    public void TheRestoreHelpEndsTheReadOnlySwitchWithTheAutoCloseText() =>
        Regex.Replace(HelpBlock().Match(RestoreScriptText()).Value, @"\s+", " ").ShouldContain(AutoCloseHelpSentence, Case.Sensitive);

    [Fact]
    public void BothRestorePathsStopOnAnAutoCloseProblemBeforeTheirSuccessLine()
    {
        var code = CodeOnly(RestoreScriptText());

        var trimmed = Lines(code).Select(static line => line.Trim()).ToList();
        var stops = Enumerable.Range(0, trimmed.Count).Where(index => trimmed[index] == "Stop-Script $autoCloseProblem").ToList();
        stops.Count.ShouldBe(2);
        stops.ShouldAllBe(index => trimmed[index - 1] == "if ($null -ne $autoCloseProblem) {", "Each stop runs only when there is a problem.");
        var first = code.IndexOf("Stop-Script $autoCloseProblem", StringComparison.Ordinal);
        var last = code.LastIndexOf("Stop-Script $autoCloseProblem", StringComparison.Ordinal);
        first.ShouldBeLessThan(code.IndexOf("Write-Output 'CSPS_Legacy_Restore is now read-only.'", StringComparison.Ordinal), "The -MakeReadOnly path stops before it says the restore is read-only.");
        last.ShouldBeLessThan(code.IndexOf("Write-Host 'CSPS_Legacy_Restore is now read-only.'", StringComparison.Ordinal));
        last.ShouldBeLessThan(code.IndexOf("if ($null -ne $readOnlyProblem) {", StringComparison.Ordinal), "The restore path stops on an auto close problem before it looks at a read-only problem.");
        last.ShouldBeGreaterThan(code.IndexOf("WriteAllText($receiptFull", StringComparison.Ordinal), "The receipt is written first.");
        var preset = code.IndexOf("$autoCloseProblem = $null", StringComparison.Ordinal);
        preset.ShouldBeGreaterThan(0);
        preset.ShouldBeLessThan(code.IndexOf("$bakFile = Get-Item", StringComparison.Ordinal), "The variable is set before the restore path's try block.");
    }

    [Fact]
    public void NothingChangesBeforeThePromptExceptTheWorkFolderAndTheCheckOnlyPreflight()
    {
        var code = CodeOnly(ReadScript());

        StateChangesBeforeThePrompt(code).ShouldBeEmpty("Only the work folder and the preflight run before the Enter prompt.");
        var folder = code.IndexOf(WorkFolderLine, StringComparison.Ordinal);
        var manager = code.IndexOf("$managerValues = Read-ManagerFile", StringComparison.Ordinal);
        var prompt = code.IndexOf(PromptLine, StringComparison.Ordinal);
        folder.ShouldBeGreaterThan(0);
        manager.ShouldBeGreaterThan(folder, "A run that creates the folder stops at the Manager file check.");
        prompt.ShouldBeGreaterThan(manager);
    }

    [Theory]
    [InlineData("Invoke-Tool @('import')\n" + PromptLine, "Invoke-Tool @('import')")]
    [InlineData("Copy-Item a b\n" + PromptLine, "Copy-Item a b")]
    [InlineData("    $x = sqllocaldb start\n" + PromptLine, "$x = sqllocaldb start")]
    [InlineData("function Foo {\n    Invoke-Tool @('import')\n}\n" + PromptLine, null)]
    [InlineData("mkdir x\n" + PromptLine, "mkdir x")]
    [InlineData("cp a b\n" + PromptLine, "cp a b")]
    [InlineData("new-item x\n" + PromptLine, "new-item x")]
    [InlineData("[void][System.IO.Directory]::CreateDirectory($x)\n" + PromptLine, "[void][System.IO.Directory]::CreateDirectory($x)")]
    [InlineData("[System.IO.File]::Copy($a, $b)\n" + PromptLine, "[System.IO.File]::Copy($a, $b)")]
    [InlineData("[void][System.Diagnostics.Process]::Start($x)\n" + PromptLine, "[void][System.Diagnostics.Process]::Start($x)")]
    [InlineData("function Get-X { 1 }\nInvoke-Tool @('import')\n" + PromptLine, "Invoke-Tool @('import')")]
    [InlineData("function Foo {\n    1\n} # end\nInvoke-Tool @('import')\n" + PromptLine, "Invoke-Tool @('import')")]
    [InlineData("function Get-X { 1 } # note\nInvoke-Tool @('import')\n" + PromptLine, "Invoke-Tool @('import')")]
    [InlineData("& 'sqllocaldb' stop\n" + PromptLine, "& 'sqllocaldb' stop")]
    [InlineData("sqllocaldb.exe stop MSSQLLocalDB\n" + PromptLine, "sqllocaldb.exe stop MSSQLLocalDB")]
    [InlineData("& sqllocaldb.exe stop x\n" + PromptLine, "& sqllocaldb.exe stop x")]
    [InlineData("& 'sqllocaldb.exe' stop x\n" + PromptLine, "& 'sqllocaldb.exe' stop x")]
    [InlineData("return mkdir x\n" + PromptLine, "return mkdir x")]
    [InlineData("rm x\n" + PromptLine, "rm x")]
    [InlineData("if ($x) { del y }\n" + PromptLine, "if ($x) { del y }")]
    [InlineData("start notepad\n" + PromptLine, "start notepad")]
    [InlineData("Write-Host 'Copy it, then start again'\n" + PromptLine, null)]
    [InlineData("$copy = 'move'\n" + PromptLine, null)]
    [InlineData("    " + WorkFolderLine + "\n" + PromptLine, null)]
    [InlineData(PreflightLine + "\n" + PromptLine, null)]
    [InlineData(PromptLine + "\nInvoke-Tool @('import')", null)]
    public void TheStateChangeScannerFindsACallBeforeThePromptOnly(string code, string? found) =>
        StateChangesBeforeThePrompt(code).ShouldBe(found is null ? [] : [found]);

    [Theory]
    [InlineData("alpha beta gamma", true)]
    [InlineData("alpha gamma beta", false)]
    [InlineData("alpha\nbeta gamma", false)]
    [InlineData("beta gamma", false)]
    public void ThePartsScannerNeedsEveryPartInOrderOnOneLine(string text, bool found) =>
        Lines(text).Any(static line => PartsInOrderOnALine(line, "alpha", "beta", "gamma")).ShouldBe(found);

    [Theory]
    [InlineData("$a.CommandText = 'ALTER DATABASE [CSPS_Legacy_Restore] SET READ_ONLY WITH ROLLBACK IMMEDIATE;'", 1)]
    [InlineData("$a.CommandText = 'ALTER DATABASE [CSPS_Dev] SET AUTO_CLOSE OFF;'\n$b.CommandText = 'ALTER DATABASE [CSPS_Legacy_Restore] SET READ_ONLY WITH ROLLBACK IMMEDIATE;'", 1)]
    [InlineData("$b.CommandText = 'ALTER DATABASE [CSPS_Legacy_Restore] SET READ_ONLY WITH ROLLBACK IMMEDIATE;'\n$a.CommandText = 'ALTER DATABASE [CSPS_Legacy_Restore] SET AUTO_CLOSE OFF;'", 1)]
    [InlineData("$a.CommandText = 'ALTER DATABASE [CSPS_Legacy_Restore] SET AUTO_CLOSE ON;'\n$b.CommandText = 'ALTER DATABASE [CSPS_Legacy_Restore] SET READ_ONLY WITH ROLLBACK IMMEDIATE;'", 1)]
    [InlineData("$a.CommandText = 'ALTER DATABASE [CSPS_Legacy_Restore] SET AUTO_CLOSE OFF;'\n$b.CommandText = 'ALTER DATABASE [CSPS_Legacy_Restore] SET READ_ONLY WITH ROLLBACK IMMEDIATE;'", 0)]
    public void TheReadOnlyStepScannerFindsAMissingWrongOrLateAutoCloseStatement(string code, int problems) =>
        ReadOnlyStepProblems(code).Count.ShouldBe(problems);

    private static string ReadScript()
    {
        var path = RepoRoot.PathOf(ScriptPath);
        File.Exists(path).ShouldBeTrue($"{ScriptPath} is missing.");
        return File.ReadAllText(path).ReplaceLineEndings("\n");
    }

    private static string RestoreScriptText()
    {
        var path = RepoRoot.PathOf(RestoreScriptPath);
        File.Exists(path).ShouldBeTrue($"{RestoreScriptPath} is missing.");
        return File.ReadAllText(path).ReplaceLineEndings("\n");
    }

    // The text of a function, from its header line to the closing brace at the start of a line.
    private static string FunctionBody(string code, string header)
    {
        var start = code.IndexOf(header, StringComparison.Ordinal);
        start.ShouldBeGreaterThanOrEqualTo(0, $"The script has no '{header}'.");
        return code[start..code.IndexOf("\n}\n", start, StringComparison.Ordinal)];
    }

    // The lines inside the block that the line at openIndex opens, up to the closing brace at the same indent.
    private static List<string> BlockOf(string[] lines, int openIndex)
    {
        var indent = lines[openIndex].Length - lines[openIndex].TrimStart().Length;
        var block = new List<string>();
        for (var index = openIndex + 1; index < lines.Length; index++)
        {
            var line = lines[index];
            if (line.Trim() == "}" && line.Length - line.TrimStart().Length == indent)
            {
                break;
            }

            block.Add(line);
        }

        return block;
    }

    // True when every part is on the line, each at or after the end of the one before.
    internal static bool PartsInOrderOnALine(string line, params string[] parts)
    {
        var at = 0;
        foreach (var part in parts)
        {
            var found = line.IndexOf(part, at, StringComparison.Ordinal);
            if (found < 0)
            {
                return false;
            }

            at = found + part.Length;
        }

        return true;
    }

    // Every trimmed code line before the Enter prompt that changes something, outside function bodies, except the work folder and the preflight.
    private static List<string> StateChangesBeforeThePrompt(string code)
    {
        var lines = Lines(code);
        var prompt = Array.FindIndex(lines, static line => line.Trim() == PromptLine);
        prompt.ShouldBeGreaterThanOrEqualTo(0, "The script has the Enter prompt.");
        var found = new List<string>();
        var inFunction = false;
        foreach (var line in lines.Take(prompt))
        {
            if (inFunction)
            {
                inFunction = !ClosesAFunction(line);
                continue;
            }

            if (line.StartsWith("function ", StringComparison.OrdinalIgnoreCase))
            {
                inFunction = !ClosesOnOneLine(line);
                continue;
            }

            var trimmed = line.Trim();
            if (trimmed != WorkFolderLine && trimmed != PreflightLine && ChangesState(trimmed))
            {
                found.Add(trimmed);
            }
        }

        return found;
    }

    // A brace at the start of the line with nothing after it but spaces or a comment.
    private static bool ClosesAFunction(string line) =>
        line.StartsWith('}') && line[1..].TrimStart() is var rest && (rest.Length == 0 || rest.StartsWith('#'));

    // The last brace of the line has nothing after it but spaces or a comment.
    private static bool ClosesOnOneLine(string line) =>
        line.LastIndexOf('}') is var at && at > 0 && ClosesAFunction(line[at..]);

    private static bool ChangesState(string line) =>
        StateChangeTokens.Any(token => line.Contains(token, StringComparison.OrdinalIgnoreCase)) || StateChangeAlias.IsMatch(line);

    // The help block and comment lines describe the rules in words; only the code is judged.
    internal static string CodeOnly(string script)
    {
        var withoutHelp = HelpBlock().Replace(script, string.Empty);
        return string.Join('\n', Lines(withoutHelp).Where(static line => !line.TrimStart().StartsWith('#')));
    }

    private static string[] Lines(string text) => text.ReplaceLineEndings("\n").Split('\n');

    private static List<string> DatabaseNames(string text) =>
        DatabaseName().Matches(text).Select(static match => match.Value).ToList();

    // The value after every -d switch (bare or in an argument array) and after every Database= or Initial Catalog= key.
    private static List<string> DatabaseValues(string text) =>
        [.. DatabaseSwitch().Matches(text).Select(static match => match.Groups["name"].Value), .. DatabaseKey().Matches(text).Select(static match => match.Groups["name"].Value)];

    // What is wrong with the restore's read-only step: no AUTO_CLOSE OFF statement, one that names another database, or one that comes after SET READ_ONLY.
    private static List<string> ReadOnlyStepProblems(string code)
    {
        var problems = new List<string>();
        var lines = Lines(code);
        var readOnly = Array.FindIndex(lines, static line => line.Contains("SET READ_ONLY", StringComparison.OrdinalIgnoreCase));
        var autoClose = Array.FindIndex(lines, static line => line.Contains("SET AUTO_CLOSE OFF", StringComparison.OrdinalIgnoreCase));
        if (readOnly < 0)
        {
            problems.Add("There is no read-only statement.");
        }

        if (autoClose < 0)
        {
            problems.Add("There is no AUTO_CLOSE OFF statement.");
            return problems;
        }

        if (!lines[autoClose].Contains("[CSPS_Legacy_Restore]", StringComparison.Ordinal))
        {
            problems.Add("The AUTO_CLOSE OFF statement names another database.");
        }

        if (readOnly >= 0 && autoClose > readOnly)
        {
            problems.Add("The AUTO_CLOSE OFF statement comes after the read-only statement.");
        }

        return problems;
    }

    private static bool NamesAManagerFlag(string line) => ManagerFlags.Any(flag => line.Contains(flag, StringComparison.Ordinal));

    private static List<string> LinesNamingSqlcmd(string code) => LinesContaining(code, "sqlcmd");

    private static List<string> LinesNamingGit(string code) => LinesContaining(code, "git");

    // Every line that names the Admins file, its path variable or its command, in any letter case, trimmed.
    private static List<string> LinesNamingTheAdminsFile(string code) =>
        Lines(code).Select(static line => line.Trim())
            .Where(static line => line.Contains("rehearsal-admins", StringComparison.OrdinalIgnoreCase) || line.Contains("$adminsFilePath", StringComparison.OrdinalIgnoreCase))
            .ToList();

    // Every line that reads a file's text: a .NET read call, a stream or a PowerShell read command, also by its short name.
    private static List<string> LinesReadingAFile(string code) =>
        Lines(code).Select(static line => line.Trim()).Where(static line => FileRead().IsMatch(line)).ToList();

    // Every line that holds the word, in any letter case, trimmed.
    private static List<string> LinesContaining(string code, string word) =>
        Lines(code).Select(static line => line.Trim()).Where(line => line.Contains(word, StringComparison.OrdinalIgnoreCase)).ToList();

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

    // A database name: CSPS_ and a word, other than the bootstrap command's variables (CSPS_BOOTSTRAP_...).
    [GeneratedRegex(@"\bCSPS_(?!BOOTSTRAP_)[A-Za-z0-9_]+", RegexOptions.CultureInvariant)]
    private static partial Regex DatabaseName();

    // The value of a -d switch: bare ("-d name") or in an argument array ("'-d', 'name'").
    [GeneratedRegex(@"(?<![\w-])'?-d'?(?:\s*,\s*|\s+)['""]?(?<name>[^\s'"",)]+)", RegexOptions.CultureInvariant)]
    private static partial Regex DatabaseSwitch();

    // The value of a Database= or Initial Catalog= key in a connection string.
    [GeneratedRegex(@"\b(?:Database|Initial\s+Catalog)\s*=\s*(?<name>[^;'""\s]+)", RegexOptions.CultureInvariant | RegexOptions.IgnoreCase)]
    private static partial Regex DatabaseKey();

    // The call operator, at the start of a line or after an opening bracket, a space, an at sign, an equals sign or a pipe.
    [GeneratedRegex(@"(?:^|[\s(@=;|])&\s", RegexOptions.CultureInvariant)]
    private static partial Regex CallOperator();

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

    [GeneratedRegex(@"File\]::(?:Read|Open)|StreamReader|FileStream|\b(?:Get-Content|Select-String|Import-\w+)\b|(?:^|[|;({=])\s*(?:gc|cat|type|sls|ipcsv)\s", RegexOptions.CultureInvariant | RegexOptions.IgnoreCase)]
    private static partial Regex FileRead();
}

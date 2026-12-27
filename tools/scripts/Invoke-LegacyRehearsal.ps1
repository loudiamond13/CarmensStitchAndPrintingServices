<#
.SYNOPSIS
    Runs the timed legacy rehearsal: restore the real backup, build the rehearsal database like the live one, add the
    Manager and the three Admins, then dry run, import and reconcile, and print how long each step took (16 D-24 to D-27).

.DESCRIPTION
    The rehearsal proves the whole legacy migration on this PC before the Phase 17 cutover. The owner runs it. The
    steps, in order:

      1. Preflight, then wait for you to press Enter, then start LocalDB and build the tools. The import tool checks the
         Admins file _local\legacy-migration\rehearsal-admins.txt before anything is dropped.
      2. Restore and fingerprint: Restore-LegacyReceipt.ps1 restores the verified .bak into the legacy restore
         database, marks it read-only and writes its own receipt, so the Phase 3 receipt is never overwritten.
      3. Schema script: the reviewed idempotent migration script is generated into _local\legacy-migration. It is
         generated with the same command CI uses, from the files in this checkout, so run the script from a checkout
         of the commit you mean to ship.
      4. Schema: the tool drops and creates the empty rehearsal database through EF (rehearsal-reset), then sqlcmd
         runs only that generated script file into it (16 D-37).
      5. Manager: the one Manager is created by the bootstrap command from _local\legacy-migration\rehearsal-manager.txt
         (keys: email, first-name, last-name). The values are never printed.
      6. Admins: the import tool adds the three Admins from the Admins file (rehearsal-admins, 17 D-35).
      7. Dry run, import and reconciliation with the import tool. With -StopAfterOrders the import stops after that
         many orders, then a new dry run and a second import finish it, then it reconciles (16 D-27).

    The first line of the time table, which is also printed before the steps, names the commit and says whether the
    working tree had changes.

    Safety rules:
      - The only databases the script names are the rehearsal database and the legacy restore. Both are fixed in the
        script. They are not parameters.
      - sqlcmd is called once, on the generated script file, and never with any other SQL.
      - The Manager file is read here. Its three values go only into the start info of the bootstrap child process,
        never onto a command line, and are never printed. The connection string is set only on that one child process.
      - The Admins file is never read here. The script only looks if it is there. The import tool reads it.
        That tool also reads the email in the Manager file, to refuse an Admin with the same email. It prints neither.
      - The script writes only into _local\legacy-migration, which is git-ignored.
      - The script reads one prompt, the Enter after the preflight. It reads no other input.
      - git is read only: rev-parse HEAD and status --porcelain, for the commit line. The status call uses
        --no-optional-locks, so git writes nothing.

    A step that fails stops the run, prints its name and exit code, and the times so far are still saved.

    Compatible with Windows PowerShell 5.1.

.PARAMETER StopAfterOrders
    Run the interrupted rehearsal: stop the first import after this many orders, then dry run again and finish it.
    The number must be lower than the number of orders the dry run reports (the first number on its Orders: line).
    Leave it out for a clean run.

.EXAMPLE
    powershell -NoProfile -ExecutionPolicy Bypass -File tools/scripts/Invoke-LegacyRehearsal.ps1

.EXAMPLE
    powershell -NoProfile -ExecutionPolicy Bypass -File tools/scripts/Invoke-LegacyRehearsal.ps1 -StopAfterOrders 40
#>
[CmdletBinding()]
param(
    [ValidateRange(1, 100000)]
    [int]$StopAfterOrders
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$repoRoot = Split-Path -Parent (Split-Path -Parent $PSScriptRoot)
$localRoot = Join-Path $repoRoot '_local'
$workFolder = Join-Path $localRoot 'legacy-migration'
$bakPath = Join-Path $localRoot 'legacy-20261006.bak'
$restoreReceiptPath = Join-Path $workFolder 'rehearsal-restore-receipt.md'
$schemaPath = Join-Path $workFolder 'rehearsal-schema.sql'
$managerFilePath = Join-Path $workFolder 'rehearsal-manager.txt'
$adminsFilePath = Join-Path $workFolder 'rehearsal-admins.txt'
$preflightPath = 'C:\Work\dev-tools\preflight.ps1'

# The only databases this script ever names, and the one connection string it hands to a child process.
$rehearsalDatabase = 'CSPS_Rehearsal'
$rehearsalConnection = 'Server=(localdb)\MSSQLLocalDB;Database=CSPS_Rehearsal;Integrated Security=true'
$localSiteAddress = 'http://localhost:5180'

$culture = [System.Globalization.CultureInfo]::InvariantCulture
$timings = New-Object System.Collections.Generic.List[object]
$runWatch = [System.Diagnostics.Stopwatch]::StartNew()
$startedAt = (Get-Date).ToUniversalTime()
$timedFilePath = Join-Path $workFolder ('rehearsal-' + $startedAt.ToString('yyyyMMdd', $culture) + 'T' + $startedAt.ToString('HHmmss', $culture) + 'Z.txt')

function Stop-Script([string]$message) {
    [Console]::Error.WriteLine($message)
    exit 1
}

# Runs a program, shows what it prints, and returns its exit code. Output goes to the console, never into a variable.
# The exit code is cleared first, so a program that cannot start fails instead of returning an old code.
function Invoke-Native([string]$file, [string[]]$arguments) {
    $previous = $ErrorActionPreference
    $ErrorActionPreference = 'Continue'
    try {
        $global:LASTEXITCODE = $null
        & $file @arguments | Out-Host
        if ($null -eq $global:LASTEXITCODE) {
            return 1
        }
        return $global:LASTEXITCODE
    }
    finally {
        $ErrorActionPreference = $previous
    }
}

# Runs git read-only and returns its output lines, or $null when git is missing or fails.
function Invoke-GitRead([string[]]$arguments) {
    $previous = $ErrorActionPreference
    $ErrorActionPreference = 'Continue'
    try {
        $global:LASTEXITCODE = $null
        $lines = @(& git @arguments)
        if ($null -eq $global:LASTEXITCODE) {
            return $null
        }
        if ($global:LASTEXITCODE -ne 0) {
            return $null
        }
        return , $lines
    }
    catch {
        return $null
    }
    finally {
        $ErrorActionPreference = $previous
    }
}

# The commit the rehearsal runs on and whether its working tree had changes. No file name is ever read into the line.
function Get-CommitLine {
    $head = Invoke-GitRead @('rev-parse', 'HEAD')
    $status = Invoke-GitRead @('--no-optional-locks', 'status', '--porcelain')
    if ($null -eq $head -or $null -eq $status -or $head.Count -ne 1 -or $head[0] -notmatch '^[0-9a-f]{40}$') {
        return 'Commit: unknown (git could not be read)'
    }
    if ($status.Count -eq 0) {
        return ('Commit: ' + $head[0] + ' (working tree clean)')
    }
    return ('Commit: ' + $head[0] + ' (working tree has changes)')
}

# One verb of the import tool, built already by the build step.
function Invoke-Tool([string[]]$verbArguments) {
    $toolArguments = @('run', '--no-build', '--project', 'tools/Csps.LegacyMigration', '--') + $verbArguments
    return (Invoke-Native 'dotnet' $toolArguments)
}

function Get-TimingLines {
    $lines = New-Object System.Collections.Generic.List[string]
    $lines.Add($commitLine)
    $lines.Add(('{0,-28} {1,10} {2,10}' -f 'Step', 'Seconds', 'Exit code'))
    foreach ($timing in $timings) {
        $lines.Add(('{0,-28} {1,10} {2,10}' -f $timing.Name, $timing.Seconds.ToString('0.0', $culture), $timing.ExitCode.ToString($culture)))
    }
    $lines.Add(('{0,-28} {1,10}' -f 'Total', $runWatch.Elapsed.TotalSeconds.ToString('0.0', $culture)))
    return $lines
}

function Save-Timings {
    [System.IO.File]::WriteAllText($timedFilePath, ((Get-TimingLines) -join "`r`n") + "`r`n", (New-Object System.Text.UTF8Encoding($false)))
}

# Times one step. A non-zero exit code stops the run after the times so far are shown and saved.
function Invoke-Step([string]$name, [scriptblock]$action) {
    Write-Host ''
    Write-Host ('== ' + $name)
    $watch = [System.Diagnostics.Stopwatch]::StartNew()
    $exitCode = 1
    try {
        $result = @(& $action)
        $exitCode = [int]$result[-1]
    }
    catch {
        [Console]::Error.WriteLine('The step stopped with an error. No details are printed.')
    }
    $watch.Stop()
    $timings.Add([pscustomobject]@{ Name = $name; Seconds = $watch.Elapsed.TotalSeconds; ExitCode = $exitCode })

    if ($exitCode -ne 0) {
        Write-Host ''
        Get-TimingLines | ForEach-Object { Write-Host $_ }
        Save-Timings
        [Console]::Error.WriteLine("The rehearsal stopped at the step '$name' (exit code $exitCode). Nothing after it was run.")
        exit $exitCode
    }
}

# Reads the Manager file. A missing file or key stops the run before anything is dropped. The values are never printed.
function Read-ManagerFile {
    if (-not (Test-Path -LiteralPath $managerFilePath -PathType Leaf)) {
        Stop-Script 'The Manager file was not found: _local\legacy-migration\rehearsal-manager.txt. Create it with the keys email, first-name and last-name.'
    }
    $found = @{}
    foreach ($line in [System.IO.File]::ReadAllLines($managerFilePath)) {
        $text = $line.Trim()
        if ($text.Length -eq 0 -or $text.StartsWith('#')) { continue }
        $split = $text.IndexOf('=')
        if ($split -lt 1) { continue }
        $found[$text.Substring(0, $split).Trim().ToLowerInvariant()] = $text.Substring($split + 1).Trim()
    }
    foreach ($key in @('email', 'first-name', 'last-name')) {
        if (-not $found.ContainsKey($key) -or [string]::IsNullOrWhiteSpace($found[$key])) {
            Stop-Script "The Manager file has no value for the key: $key."
        }
    }
    # A bracket means the text to fill in is still there.
    foreach ($key in @('email', 'first-name', 'last-name')) {
        if ($found[$key] -match '[<>]') {
            Stop-Script "The Manager file still has an angle bracket in the key: $key. Nothing was dropped."
        }
    }
    # The same rules as the bootstrap command, checked here before anything is dropped.
    if ($found['email'].Length -gt 256 -or $found['email'] -cnotmatch '^[^\s@,;:"<>()]+@[A-Za-z0-9-]+(\.[A-Za-z0-9-]+)+$') {
        Stop-Script 'The email in the Manager file is not a plain address. Nothing was dropped.'
    }
    foreach ($key in @('first-name', 'last-name')) {
        if ($found[$key].Length -gt 100) {
            Stop-Script "The Manager file has a value that is longer than 100 characters for the key: $key. Nothing was dropped."
        }
        if ($found[$key] -match '[,;:"''\u2018\u2019\u201C\u201D]$') {
            Stop-Script "The Manager file has extra punctuation at the end of the key: $key. Nothing was dropped."
        }
    }
    return $found
}

# The bootstrap command prints the email it queued, so its output is captured and never shown on success. On failure the text
# is shown with the three Manager values hidden.
function Invoke-BootstrapManager($managerValues) {
    $start = New-Object System.Diagnostics.ProcessStartInfo
    $start.FileName = 'dotnet'
    $start.Arguments = 'run --no-build --project tools/Csps.BootstrapManager -- --confirm-database ' + $rehearsalDatabase + ' --public-base-url ' + $localSiteAddress
    $start.WorkingDirectory = $repoRoot
    $start.UseShellExecute = $false
    $start.RedirectStandardInput = $true
    $start.RedirectStandardOutput = $true
    $start.RedirectStandardError = $true
    # Set on the child process only, never on this process or the machine.
    $start.EnvironmentVariables['CSPS_BOOTSTRAP_CONNECTION'] = $rehearsalConnection
    $start.EnvironmentVariables['CSPS_BOOTSTRAP_EMAIL'] = $managerValues['email']
    $start.EnvironmentVariables['CSPS_BOOTSTRAP_FIRST_NAME'] = $managerValues['first-name']
    $start.EnvironmentVariables['CSPS_BOOTSTRAP_LAST_NAME'] = $managerValues['last-name']
    $start.EnvironmentVariables['DOTNET_ENVIRONMENT'] = 'Development'

    $process = [System.Diagnostics.Process]::Start($start)
    try {
        $process.StandardInput.Close()
        $outputTask = $process.StandardOutput.ReadToEndAsync()
        $errorTask = $process.StandardError.ReadToEndAsync()
        $process.WaitForExit()
        $childExit = $process.ExitCode
        $childText = $outputTask.Result + "`n" + $errorTask.Result
    }
    finally {
        $process.Dispose()
    }

    if ($childExit -eq 0) {
        Write-Host 'Manager seeded'
        return 0
    }
    foreach ($hidden in @($managerValues['email'], $managerValues['first-name'], $managerValues['last-name'])) {
        $childText = [regex]::Replace($childText, [regex]::Escape($hidden), '[hidden]', [System.Text.RegularExpressions.RegexOptions]::IgnoreCase)
    }
    Write-Host $childText.Trim()
    Write-Host 'The bootstrap command did not seed the Manager (exit codes: 2 refused, 64 a problem with the arguments or settings, 1 failed).'
    return $childExit
}

# Everything that depends only on files and installed tools is checked before any database is touched.
if (-not (Test-Path -LiteralPath $localRoot -PathType Container)) {
    Stop-Script 'The _local folder was not found. Put the verified backup in it first.'
}
if ((Get-Item -LiteralPath $localRoot -Force).Attributes -band [System.IO.FileAttributes]::ReparsePoint) {
    Stop-Script 'Refusing to run: the _local folder must not be a link.'
}
# A missing work folder means the Manager file is missing too, so a run that creates it stops at the Manager file check, before the prompt.
if (-not (Test-Path -LiteralPath $workFolder -PathType Container)) {
    [void](New-Item -ItemType Directory -Path $workFolder)
}
if ((Get-Item -LiteralPath $workFolder -Force).Attributes -band [System.IO.FileAttributes]::ReparsePoint) {
    Stop-Script 'Refusing to run: _local\legacy-migration must not be a link.'
}
if (-not (Test-Path -LiteralPath $preflightPath -PathType Leaf)) {
    Stop-Script 'The shared-machine preflight script was not found. Run the rehearsal on the owner PC.'
}
if ($null -eq (Get-Command sqlcmd -ErrorAction SilentlyContinue)) {
    Stop-Script 'sqlcmd was not found. Install the SQL Server command-line tools, then run this again.'
}
$managerValues = Read-ManagerFile
if (-not (Test-Path -LiteralPath $adminsFilePath -PathType Leaf)) {
    Stop-Script 'The Admins file was not found: _local\legacy-migration\rehearsal-admins.txt. Create it as the rehearsal guide says.'
}

Set-Location $repoRoot

Write-Host '== Preflight'
[void](Invoke-Native 'powershell' @('-NoProfile', '-ExecutionPolicy', 'Bypass', '-File', $preflightPath, '-Ports', '5180,5115,7028,5199'))
Write-Host 'Read the preflight lines above. If another project is busy, press Ctrl+C now and wait. Nothing has been changed yet.'
[void](Read-Host 'Press Enter to start the rehearsal, or Ctrl+C to stop')
$runWatch.Restart()

$commitLine = Get-CommitLine
Write-Host $commitLine

Write-Host ''
Write-Host '== Start LocalDB'
$localDbExit = Invoke-Native 'sqllocaldb' @('start', 'MSSQLLocalDB')
if ($localDbExit -ne 0) {
    Stop-Script 'LocalDB could not be started.'
}

Write-Host ''
Write-Host '== Build the tools (not timed)'
foreach ($project in @('tools/Csps.LegacyMigration', 'tools/Csps.BootstrapManager')) {
    $buildExit = Invoke-Native 'dotnet' @('build', $project, '-nologo', '-v', 'q')
    if ($buildExit -ne 0) {
        Stop-Script "The build of $project failed (exit code $buildExit). Nothing was changed."
    }
}
$toolsExit = Invoke-Native 'dotnet' @('tool', 'restore')
if ($toolsExit -ne 0) {
    Stop-Script "The local tools could not be restored (exit code $toolsExit). Nothing was changed."
}

Write-Host ''
Write-Host '== Check the Admins file (not timed)'
$adminsCheckExit = Invoke-Tool @('rehearsal-admins', '--dry-run')
if ($adminsCheckExit -ne 0) {
    Stop-Script "The Admins file was refused (exit code $adminsCheckExit). Nothing was dropped."
}

Invoke-Step 'restore and fingerprint' {
    return (Invoke-Native 'powershell' @('-NoProfile', '-ExecutionPolicy', 'Bypass', '-File', (Join-Path $PSScriptRoot 'Restore-LegacyReceipt.ps1'), '-BakPath', $bakPath, '-Replace', '-ReceiptPath', $restoreReceiptPath, '-MakeReadOnly'))
}

Invoke-Step 'schema script' {
    return (Invoke-Native 'dotnet' @('ef', 'migrations', 'script', '--idempotent', '--project', 'src/Csps.Infrastructure', '--startup-project', 'src/Csps.Server', '--output', $schemaPath))
}

Invoke-Step 'schema' {
    $resetExit = Invoke-Tool @('rehearsal-reset')
    if ($resetExit -ne 0) {
        return $resetExit
    }
    return (Invoke-Native 'sqlcmd' @('-S', '(localdb)\MSSQLLocalDB', '-d', 'CSPS_Rehearsal', '-b', '-I', '-i', $schemaPath))
}

Invoke-Step 'manager' {
    return (Invoke-BootstrapManager $managerValues)
}

Invoke-Step 'admins' {
    return (Invoke-Tool @('rehearsal-admins'))
}

if ($PSBoundParameters.ContainsKey('StopAfterOrders')) {
    Invoke-Step 'dry run' { return (Invoke-Tool @('dry-run')) }
    Invoke-Step 'import (stopped)' { return (Invoke-Tool @('import', '--stop-after-orders', [string]$StopAfterOrders)) }
    Invoke-Step 'dry run (resume)' { return (Invoke-Tool @('dry-run')) }
    Invoke-Step 'import (resume)' { return (Invoke-Tool @('import')) }
}
else {
    Invoke-Step 'dry run' { return (Invoke-Tool @('dry-run')) }
    Invoke-Step 'import' { return (Invoke-Tool @('import')) }
}

Invoke-Step 'reconciliation' { return (Invoke-Tool @('reconcile')) }

$runWatch.Stop()
Write-Host ''
Get-TimingLines | ForEach-Object { Write-Host $_ }
Save-Timings
Write-Host ''
Write-Host 'The rehearsal finished and the reconciliation passed. The step times are saved in _local\legacy-migration.'

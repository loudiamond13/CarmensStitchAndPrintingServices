<#
.SYNOPSIS
    Restores the legacy .bak into CSPS_Legacy_Restore on (localdb)\MSSQLLocalDB and writes a receipt of table names
    and row counts (D-04).

.DESCRIPTION
    The cutover proves the legacy backup by restoring it on this machine before the host database is deleted. The
    receipt records what the backup holds without copying any of it: table names and row counts only.

    Safety rules:
      - The .bak must be inside this project's _local folder and must end in .bak. Anything else is refused before
        any connection is opened. The .bak never leaves _local (it is git-ignored and is never uploaded).
      - It connects ONLY to (localdb)\MSSQLLocalDB and restores ONLY into CSPS_Legacy_Restore. Both are fixed in the
        script. They are not parameters, so a typo cannot point it at CSPS_Dev, CSPS_E2E or a BetsLLC_* database,
        which TheBETSLLC shares this instance with.
      - If CSPS_Legacy_Restore already exists, it stops. -Replace drops that exact name and restores again, but only
        after the new .bak has been read (RESTORE FILELISTONLY) and verified (RESTORE VERIFYONLY, which checks the
        backup checksums when the backup has them), so a bad file never costs the restore already there. Nothing else
        is ever dropped.
      - The receipt query reads catalog views only (sys.tables, sys.schemas, sys.partitions). It never reads a row
        of any user table, so no legacy value can reach the receipt, git or chat.
      - The receipt holds the .bak file name (not its folder), size, SHA-256, restore time, table count, total rows
        and one row count per table. Those are production table names and volumes, so the receipt is written to the
        git-ignored _local folder and never committed. A -ReceiptPath inside the repository but outside _local is
        refused.

    Compatible with Windows PowerShell 5.1 (uses System.Data.SqlClient from the .NET Framework).

.PARAMETER BakPath
    The .bak file, inside the project's _local folder. A relative path is taken from the current folder.

.PARAMETER Replace
    Drop an existing CSPS_Legacy_Restore first, then restore.

.PARAMETER ReceiptPath
    Where to write the Markdown receipt. Default: _local\legacy-receipt.md (git-ignored).

.PARAMETER Status
    Only report whether CSPS_Legacy_Restore exists. Prints one line: "CSPS_Legacy_Restore: present (read-only: yes)",
    "CSPS_Legacy_Restore: present (read-only: no)" or "CSPS_Legacy_Restore: absent". It reads one catalog view
    (master.sys.databases) for that fixed name, takes no .bak, writes no receipt and changes nothing. It cannot be
    combined with the restore parameters.

.PARAMETER MakeReadOnly
    Mark CSPS_Legacy_Restore read-only in the database engine (D-20), so no program can write to it, not only the
    discovery tool. With a restore, it runs after the restore and the table count are done. On its own, it marks an
    existing restore and prints "CSPS_Legacy_Restore is now read-only.", or "CSPS_Legacy_Restore is not on
    (localdb)\MSSQLLocalDB. Nothing was changed." when the restore is absent. It names only CSPS_Legacy_Restore and
    never turns the flag off. It cuts off any open connection to the restore. It also briefly empties the
    query plan cache of the shared instance, so the other project recompiles its next queries. No data changes.
    A later restore with -Replace needs the switch again.
    It turns the auto close setting off first, so an idle restore is never closed and reopened. If the restore is
    already read-only with auto close still on, it changes nothing and says to restore again.

.EXAMPLE
    powershell -NoProfile -ExecutionPolicy Bypass -File tools/scripts/Restore-LegacyReceipt.ps1 -BakPath _local\legacy.bak

.EXAMPLE
    powershell -NoProfile -ExecutionPolicy Bypass -File tools/scripts/Restore-LegacyReceipt.ps1 -BakPath _local\legacy.bak -Replace

.EXAMPLE
    powershell -NoProfile -ExecutionPolicy Bypass -File tools/scripts/Restore-LegacyReceipt.ps1 -Status

.EXAMPLE
    powershell -NoProfile -ExecutionPolicy Bypass -File tools/scripts/Restore-LegacyReceipt.ps1 -MakeReadOnly
#>
[CmdletBinding()]
param(
    [Parameter(ParameterSetName = 'Restore', Mandatory = $true)]
    [string]$BakPath,

    [Parameter(ParameterSetName = 'Restore')]
    [switch]$Replace,

    [Parameter(ParameterSetName = 'Restore')]
    [string]$ReceiptPath,

    [Parameter(ParameterSetName = 'Restore')]
    [Parameter(ParameterSetName = 'MarkReadOnly', Mandatory = $true)]
    [switch]$MakeReadOnly,

    [Parameter(ParameterSetName = 'Status', Mandatory = $true)]
    [switch]$Status
)

# The parameter sets have no default: with one, a lone -MakeReadOnly would pick Restore and ask for -BakPath.
Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

# The only server and database this script ever uses (D-04).
$connectionString = 'Server=(localdb)\MSSQLLocalDB;Database=master;Integrated Security=true'
$repoRoot = Split-Path -Parent (Split-Path -Parent $PSScriptRoot)

function Stop-Script([string]$message) {
    [Console]::Error.WriteLine($message)
    exit 1
}

function Get-FullPath([string]$path) {
    if (-not [System.IO.Path]::IsPathRooted($path)) {
        $path = Join-Path (Get-Location).ProviderPath $path
    }
    return [System.IO.Path]::GetFullPath($path)
}

function Resolve-LocalBak([string]$path) {
    $localRoot = Get-FullPath (Join-Path $repoRoot '_local')
    $full = Get-FullPath $path

    if (-not $full.EndsWith('.bak', [System.StringComparison]::OrdinalIgnoreCase)) {
        Stop-Script 'Refusing to run: -BakPath must be a file that ends in .bak.'
    }
    if (-not $full.StartsWith($localRoot + '\', [System.StringComparison]::OrdinalIgnoreCase)) {
        Stop-Script "Refusing to run: the .bak must be inside this project's _local folder."
    }
    if (-not (Test-Path -LiteralPath $full -PathType Leaf)) {
        Stop-Script 'Refusing to run: the .bak file was not found.'
    }
    # A link inside _local could point anywhere, so a linked file is refused, and so is a link on any folder between the file and _local.
    $item = Get-Item -LiteralPath $full -Force
    if ($item.Attributes -band [System.IO.FileAttributes]::ReparsePoint) {
        Stop-Script 'Refusing to run: the .bak must not be a link.'
    }
    $dir = Split-Path -Parent $full
    while ($dir.Length -ge $localRoot.Length) {
        if ((Get-Item -LiteralPath $dir -Force).Attributes -band [System.IO.FileAttributes]::ReparsePoint) {
            Stop-Script 'Refusing to run: no folder on the way to the .bak, including _local, may be a link.'
        }
        $dir = Split-Path -Parent $dir
    }
    return $full
}

function ConvertTo-FileSafeName([string]$name) {
    return ($name -replace '[^A-Za-z0-9_-]', '_')
}

function ConvertTo-SqlLiteral([string]$value) {
    return "N'" + $value.Replace("'", "''") + "'"
}

# The database's own message (16 D-111), not PowerShell's wrapper and not the Windows error a lost connection carries under it.
function Get-DatabaseMessage($failure) {
    $problem = $failure.Exception
    while ($null -ne $problem) {
        if ($problem -is [System.Data.SqlClient.SqlException]) { return $problem.Message }
        $problem = $problem.InnerException
    }
    return $failure.Exception.GetBaseException().Message
}

# The restore's flags (D-20, 16 D-97, D-104): reads them first. AUTO_CLOSE goes off before read-only, so an idle restore never
# closes and reopens looking writable. A restore that is already read-only with auto close on is left as it is, because a
# read-only database cannot change that setting. Returns a sentence to stop with, or $null. Both statements name the fixed restore.
function Set-RestoreReadOnly($openConnection) {
    $alreadyReadOnly = $false
    $autoCloseOn = $false
    $flags = $openConnection.CreateCommand()
    $flags.CommandText = 'SELECT is_read_only, is_auto_close_on FROM master.sys.databases WHERE name = N''CSPS_Legacy_Restore'';'
    $flagReader = $flags.ExecuteReader()
    try {
        if ($flagReader.Read()) {
            $alreadyReadOnly = [bool]$flagReader.GetBoolean(0)
            $autoCloseOn = [bool]$flagReader.GetBoolean(1)
        }
    }
    finally {
        $flagReader.Dispose()
    }

    if ($autoCloseOn -and $alreadyReadOnly) {
        return 'CSPS_Legacy_Restore is read-only and its auto close setting is still on. A read-only database cannot turn that setting off, so it was left as it is. Restore it again from the backup with -Replace and -MakeReadOnly.'
    }
    if ($autoCloseOn) {
        $autoClose = $openConnection.CreateCommand()
        $autoClose.CommandText = 'ALTER DATABASE [CSPS_Legacy_Restore] SET AUTO_CLOSE OFF;'
        $autoClose.CommandTimeout = 0
        try {
            [void]$autoClose.ExecuteNonQuery()
        }
        catch {
            return "The auto close setting of CSPS_Legacy_Restore could not be turned off, so it was not marked read-only: $(Get-DatabaseMessage $_) Run the script with -MakeReadOnly on its own to try again."
        }
    }

    $readOnly = $openConnection.CreateCommand()
    $readOnly.CommandText = 'ALTER DATABASE [CSPS_Legacy_Restore] SET READ_ONLY WITH ROLLBACK IMMEDIATE;'
    $readOnly.CommandTimeout = 0
    [void]$readOnly.ExecuteNonQuery()
    return $null
}

# Every refusal that depends only on the arguments happens here, before any connection is opened.
if ($PSCmdlet.ParameterSetName -eq 'Restore') {
    $bakFull = Resolve-LocalBak $BakPath
    $receiptTarget = $ReceiptPath
    if ([string]::IsNullOrWhiteSpace($receiptTarget)) {
        $receiptTarget = Join-Path $repoRoot '_local\legacy-receipt.md'
    }
    $receiptFull = Get-FullPath $receiptTarget
    if (-not $receiptFull.EndsWith('.md', [System.StringComparison]::OrdinalIgnoreCase)) {
        Stop-Script 'Refusing to run: -ReceiptPath must end in .md.'
    }
    $repoFull = Get-FullPath $repoRoot
    $localFull = Get-FullPath (Join-Path $repoRoot '_local')
    if ($receiptFull.StartsWith($repoFull + '\', [System.StringComparison]::OrdinalIgnoreCase) -and
        -not $receiptFull.StartsWith($localFull + '\', [System.StringComparison]::OrdinalIgnoreCase)) {
        Stop-Script "Refusing to run: -ReceiptPath must be inside this project's _local folder when it is inside the repository (the receipt lists production table names and is never committed)."
    }
}

# -Status reads one catalog row for the fixed name and changes nothing.
if ($Status) {
    Add-Type -AssemblyName System.Data
    $statusConnection = New-Object System.Data.SqlClient.SqlConnection $connectionString
    try {
        $statusConnection.Open()
        $statusQuery = $statusConnection.CreateCommand()
        $statusQuery.CommandText = 'SELECT is_read_only FROM master.sys.databases WHERE name = N''CSPS_Legacy_Restore'';'
        $isReadOnly = $statusQuery.ExecuteScalar()
    }
    finally {
        $statusConnection.Dispose()
    }
    if ($null -eq $isReadOnly) {
        Write-Output 'CSPS_Legacy_Restore: absent'
    }
    elseif ([bool]$isReadOnly) {
        Write-Output 'CSPS_Legacy_Restore: present (read-only: yes)'
    }
    else {
        Write-Output 'CSPS_Legacy_Restore: present (read-only: no)'
    }
    exit 0
}

# -MakeReadOnly alone marks the existing restore and does nothing else.
if ($PSCmdlet.ParameterSetName -eq 'MarkReadOnly') {
    Add-Type -AssemblyName System.Data
    $markConnection = New-Object System.Data.SqlClient.SqlConnection $connectionString
    try {
        $markConnection.Open()
        $markExists = $markConnection.CreateCommand()
        $markExists.CommandText = 'SELECT COUNT(*) FROM master.sys.databases WHERE name = N''CSPS_Legacy_Restore'';'
        if (([int]$markExists.ExecuteScalar()) -eq 0) {
            Write-Output 'CSPS_Legacy_Restore is not on (localdb)\MSSQLLocalDB. Nothing was changed.'
        }
        else {
            $autoCloseProblem = Set-RestoreReadOnly $markConnection
            if ($null -ne $autoCloseProblem) {
                Stop-Script $autoCloseProblem
            }
            Write-Output 'CSPS_Legacy_Restore is now read-only.'
        }
    }
    finally {
        $markConnection.Dispose()
    }
    exit 0
}

Add-Type -AssemblyName System.Data
$connection = New-Object System.Data.SqlClient.SqlConnection $connectionString
$readOnlyProblem = $null
$autoCloseProblem = $null
try {
    $bakFile = Get-Item -LiteralPath $bakFull
    Write-Host "Hashing $($bakFile.Name) ($([math]::Round($bakFile.Length / 1MB, 1)) MB)..."
    $sha256 = (Get-FileHash -LiteralPath $bakFull -Algorithm SHA256).Hash.ToLowerInvariant()

    $connection.Open()

    $exists = $connection.CreateCommand()
    $exists.CommandText = 'SELECT COUNT(*) FROM master.sys.databases WHERE name = N''CSPS_Legacy_Restore'';'
    $present = ([int]$exists.ExecuteScalar()) -gt 0

    if ($present -and -not $Replace) {
        Stop-Script 'CSPS_Legacy_Restore already exists on (localdb)\MSSQLLocalDB. Nothing was changed. Use -Replace to drop it and restore again.'
    }
    # The backup's file list says which files to restore and where to put them.
    $list = $connection.CreateCommand()
    $list.CommandText = 'RESTORE FILELISTONLY FROM DISK = @path;'
    $list.CommandTimeout = 0
    [void]$list.Parameters.AddWithValue('@path', $bakFull)
    $files = New-Object System.Collections.Generic.List[object]
    $reader = $list.ExecuteReader()
    try {
        $nameColumn = $reader.GetOrdinal('LogicalName')
        $typeColumn = $reader.GetOrdinal('Type')
        while ($reader.Read()) {
            $files.Add([pscustomobject]@{ Logical = $reader.GetString($nameColumn); Type = $reader.GetString($typeColumn) })
        }
    }
    finally {
        $reader.Dispose()
    }
    if ($files.Count -eq 0) {
        Stop-Script 'The backup lists no files to restore.'
    }
    if (@($files | Where-Object { $_.Type -ne 'D' -and $_.Type -ne 'L' }).Count -gt 0) {
        Stop-Script 'The backup holds a file type this script does not restore (only data and log files).'
    }

    $folderQuery = $connection.CreateCommand()
    $folderQuery.CommandText = 'SELECT CONVERT(nvarchar(4000), SERVERPROPERTY(''InstanceDefaultDataPath''));'
    $dataFolder = $folderQuery.ExecuteScalar()
    if ($dataFolder -is [System.DBNull] -or [string]::IsNullOrWhiteSpace([string]$dataFolder)) {
        $fallback = $connection.CreateCommand()
        $fallback.CommandText = 'SELECT physical_name FROM master.sys.master_files WHERE database_id = 1 AND file_id = 1;'
        $dataFolder = Split-Path -Parent ([string]$fallback.ExecuteScalar())
    }
    $dataFolder = ([string]$dataFolder).TrimEnd('\')

    $moves = New-Object System.Collections.Generic.List[string]
    $dataIndex = 0
    foreach ($file in $files) {
        $safe = ConvertTo-FileSafeName $file.Logical
        if ($file.Type -eq 'L') {
            $extension = 'ldf'
        }
        elseif ($dataIndex -eq 0) {
            $extension = 'mdf'
            $dataIndex++
        }
        else {
            $extension = 'ndf'
            $dataIndex++
        }
        $target = "$dataFolder\CSPS_Legacy_Restore_$safe.$extension"
        $moves.Add('MOVE ' + (ConvertTo-SqlLiteral $file.Logical) + ' TO ' + (ConvertTo-SqlLiteral $target))
    }

    # The backup must be readable and intact before anything is dropped.
    Write-Host 'Verifying the backup...'
    $verify = $connection.CreateCommand()
    $verify.CommandText = 'RESTORE VERIFYONLY FROM DISK = @path;'
    $verify.CommandTimeout = 0
    [void]$verify.Parameters.AddWithValue('@path', $bakFull)
    try {
        [void]$verify.ExecuteNonQuery()
    }
    catch {
        Stop-Script 'The backup failed RESTORE VERIFYONLY, so it is not usable. Nothing was dropped or changed.'
    }

    if ($present) {
        $drop = $connection.CreateCommand()
        $drop.CommandText = 'ALTER DATABASE [CSPS_Legacy_Restore] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE [CSPS_Legacy_Restore];'
        [void]$drop.ExecuteNonQuery()
        Write-Host 'Dropped the existing CSPS_Legacy_Restore.'
    }

    Write-Host 'Restoring into CSPS_Legacy_Restore on (localdb)\MSSQLLocalDB...'
    $restore = $connection.CreateCommand()
    $restore.CommandText = 'RESTORE DATABASE [CSPS_Legacy_Restore] FROM DISK = @path WITH ' + ($moves -join ', ') + ', RECOVERY;'
    $restore.CommandTimeout = 0
    [void]$restore.Parameters.AddWithValue('@path', $bakFull)
    [void]$restore.ExecuteNonQuery()
    $restoredAt = Get-Date -Format 'yyyy-MM-ddTHH:mm:sszzz'

    # Names and counts from catalog views only. No user table is ever read.
    $counts = $connection.CreateCommand()
    $counts.CommandText = @"
SELECT s.name AS SchemaName, t.name AS TableName, SUM(p.rows) AS RowCountTotal
FROM [CSPS_Legacy_Restore].sys.tables AS t
JOIN [CSPS_Legacy_Restore].sys.schemas AS s ON s.schema_id = t.schema_id
JOIN [CSPS_Legacy_Restore].sys.partitions AS p ON p.object_id = t.object_id AND p.index_id IN (0, 1)
GROUP BY s.name, t.name
ORDER BY s.name, t.name;
"@
    $counts.CommandTimeout = 0
    $tables = New-Object System.Collections.Generic.List[object]
    $reader = $counts.ExecuteReader()
    try {
        while ($reader.Read()) {
            $tables.Add([pscustomobject]@{
                    Name = $reader.GetString(0) + '.' + $reader.GetString(1)
                    Rows = [int64]$reader.GetInt64(2)
                })
        }
    }
    finally {
        $reader.Dispose()
    }

    # Last, after the catalog reads, because the flag cuts off open connections.
    if ($MakeReadOnly) {
        try {
            $autoCloseProblem = Set-RestoreReadOnly $connection
        }
        catch {
            $readOnlyProblem = Get-DatabaseMessage $_
        }
    }
}
finally {
    $connection.Dispose()
}

$totalRows = [int64]0
foreach ($table in $tables) { $totalRows += $table.Rows }

$now = Get-Date -Format 'yyyy-MM-ddTHH:mm:sszzz'
$created = $now
if (Test-Path -LiteralPath $receiptFull -PathType Leaf) {
    $old = [regex]::Match((Get-Content -LiteralPath $receiptFull -Raw), '\*Created: (?<created>\S+)')
    if ($old.Success) { $created = $old.Groups['created'].Value }
}

$culture = [System.Globalization.CultureInfo]::InvariantCulture
$lines = New-Object System.Collections.Generic.List[string]
$lines.Add('# Legacy database restore receipt')
$lines.Add('')
$lines.Add("*Created: $created $([char]0x00B7) Updated: $now*")
$lines.Add('')
$lines.Add('Table names and row counts only. No data value from the legacy database is in this file (D-04).')
$lines.Add('')
$lines.Add('| Item | Value |')
$lines.Add('|---|---|')
$lines.Add('| .bak file name | ' + $bakFile.Name + ' |')
$lines.Add('| .bak size (bytes) | ' + $bakFile.Length.ToString('N0', $culture) + ' |')
$lines.Add('| .bak SHA-256 | ' + $sha256 + ' |')
$lines.Add('| Restored at | ' + $restoredAt + ' |')
$lines.Add('| Restored into | CSPS_Legacy_Restore on (localdb)\MSSQLLocalDB |')
$lines.Add('| Tables | ' + $tables.Count.ToString($culture) + ' |')
$lines.Add('| Total rows | ' + $totalRows.ToString('N0', $culture) + ' |')
$lines.Add('')
$lines.Add('## Tables')
$lines.Add('')
$lines.Add('| Schema.Table | Rows |')
$lines.Add('|---|---:|')
foreach ($table in $tables) {
    $lines.Add('| ' + $table.Name.Replace('|', '\|') + ' | ' + $table.Rows.ToString('N0', $culture) + ' |')
}

$receiptFolder = Split-Path -Parent $receiptFull
if (-not (Test-Path -LiteralPath $receiptFolder -PathType Container)) {
    [void](New-Item -ItemType Directory -Path $receiptFolder)
}
[System.IO.File]::WriteAllText($receiptFull, ($lines -join "`r`n") + "`r`n", (New-Object System.Text.UTF8Encoding($false)))

Write-Host ''
Write-Host "Restored $($bakFile.Name) into CSPS_Legacy_Restore."
Write-Host "Tables: $($tables.Count). Total rows: $($totalRows.ToString('N0', $culture))."
Write-Host "SHA-256: $sha256"
Write-Host "Receipt: $receiptFull"
if ($MakeReadOnly) {
    if ($null -ne $autoCloseProblem) {
        Stop-Script $autoCloseProblem
    }
    if ($null -ne $readOnlyProblem) {
        Stop-Script "The restore is in place, but it could not be marked read-only: $readOnlyProblem Run the script with -MakeReadOnly on its own to try again."
    }
    Write-Host 'CSPS_Legacy_Restore is now read-only.'
}

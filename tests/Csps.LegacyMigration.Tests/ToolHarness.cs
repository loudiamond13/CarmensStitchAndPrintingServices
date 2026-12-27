using System.Diagnostics;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using Csps.Legacy.Shared.People;
using Csps.Legacy.Shared.Source;
using Csps.Legacy.Testing;
using Csps.LegacyMigration.Guards;
using Csps.LegacyMigration.Hosting;
using Csps.LegacyMigration.Importing;
using Csps.Testing;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace Csps.LegacyMigration.Tests;

/// <summary>
/// The amounts the fake restore carries into a run, and the check that a text does not hold one. Amounts are looked for as whole numbers in the
/// text without its hashes, because a hash is a long run of hex characters and a time holds a seven-digit fraction.
/// </summary>
internal static partial class FakeAmounts
{
    /// <summary>The total the harness writes for the first order, in place of the kit's 1700.</summary>
    public const int FirstOrderTotal = 1600;

    /// <summary>The total the harness writes for the second order.</summary>
    public const int SecondOrderTotal = 550;

    /// <summary>
    /// Gets the amounts to look for: the order totals, a payment, a balance, the expenses and a transfer. The small ones (40, 50, 100, 150) stay
    /// out, because a count or a time can hold the same number.
    /// </summary>
    public static IReadOnlyList<string> All { get; } =
    [
        "1700",
        FirstOrderTotal.ToString(CultureInfo.InvariantCulture),
        SecondOrderTotal.ToString(CultureInfo.InvariantCulture),
        "250",
        "55.25",
        "800",
        "450",
        "120",
        "125.5",
        "200",
    ];

    /// <summary>
    /// Tells whether the text holds the number as a number of its own: not inside a longer run of digits and not as a fraction of another number.
    /// Thousands commas and the zeros that end a fraction do not hide it, so the money format the tool prints is seen too.
    /// </summary>
    /// <param name="text">The text to look in.</param>
    /// <param name="number">The number.</param>
    /// <returns>True when the text holds it.</returns>
    public static bool HoldsWholeNumber(string text, string number)
    {
        ArgumentNullException.ThrowIfNull(text);
        ArgumentNullException.ThrowIfNull(number);

        var endingZeros = number.Contains('.', StringComparison.Ordinal) ? "0*" : string.Empty;
        var whole = "(?<![0-9.])" + Regex.Escape(number) + endingZeros + "(?![0-9])";

        // Both forms, because a comma can part two amounts in a list as well as the thousands of one.
        return new[] { text, GroupComma().Replace(text, string.Empty) }
            .Any(form => Regex.IsMatch(form, whole, RegexOptions.None, TimeSpan.FromSeconds(2)));
    }

    /// <summary>Replaces every run of 32 or more hex characters and every guid (as in a test database name) with a space.</summary>
    /// <param name="text">The text.</param>
    /// <returns>The text without its hashes and guids.</returns>
    public static string WithoutHashes(string text)
    {
        ArgumentNullException.ThrowIfNull(text);

        return HexRun().Replace(text, " ");
    }

    [GeneratedRegex("(?<=[0-9]),(?=[0-9]{3}(?![0-9]))", RegexOptions.None, 2000)]
    private static partial Regex GroupComma();

    [GeneratedRegex("[0-9a-fA-F]{32,}|[0-9a-fA-F]{8}(?:-[0-9a-fA-F]{4}){3}-[0-9a-fA-F]{12}", RegexOptions.None, 2000)]
    private static partial Regex HexRun();
}

/// <summary>What one run of the tool printed and returned.</summary>
/// <param name="ExitCode">The exit code.</param>
/// <param name="Output">Everything written to the output writer.</param>
/// <param name="Error">Everything written to the error writer.</param>
internal sealed record ToolRun(int ExitCode, string Output, string Error);

/// <summary>One read-only or writable switch the harness made on its restore.</summary>
/// <param name="Utc">The time just before the switch, in round-trip UTC text.</param>
/// <param name="Direction"><c>read-only</c> or <c>writable</c>.</param>
internal sealed record SwitchEvent(string Utc, string Direction);

/// <summary>When one read of the flag started and ended, in UTC.</summary>
/// <param name="Start">The start.</param>
/// <param name="End">The end.</param>
internal sealed record ReadSpan(DateTimeOffset Start, DateTimeOffset End);

/// <summary>The three views of the restore's read-only flag, and how many catalog rows the fresh view saw for the restore's name.</summary>
/// <param name="Master">The flag as the master database shows it.</param>
/// <param name="Own">The flag as the tool reads it (the harness's connection string to the restore).</param>
/// <param name="Fresh">The flag through a new unpooled connection to the restore.</param>
/// <param name="FreshRows">How many catalog rows the fresh view saw, so zero or two rows is told apart from writable.</param>
internal sealed record FlagViews(bool Master, bool Own, bool Fresh, int FreshRows)
{
    /// <summary>Gets a value indicating whether all three views say read-only and the fresh view saw exactly one row.</summary>
    public bool AllReadOnly => Master && Own && Fresh && FreshRows == 1;
}

/// <summary>
/// What the harness shows about the fake restore's read-only flag. Per harness: every line shown and every switch made. For the whole test run
/// (never reset): the switches made, the waits for a switch to show, the switches repeated and the losses, apart for the ones a test armed on purpose.
/// A loss no test armed fails the test that saw it, so nothing here hides one.
/// </summary>
internal sealed class ReadOnlyFlagLog
{
    private static int _switches;
    private static int _waits;
    private static int _repeats;
    private static int _armedLosses;
    private static int _unarmedLosses;

    private readonly List<string> _lines = [];
    private readonly List<SwitchEvent> _events = [];

    /// <summary>Gets the switches all harnesses of this run made, to read-only and to writable.</summary>
    public static int Switches => Volatile.Read(ref _switches);

    /// <summary>Gets the reads all harnesses of this run waited for after a switch until the views agreed.</summary>
    public static int Waits => Volatile.Read(ref _waits);

    /// <summary>Gets the read-only switches the harnesses repeated because the first one did not show.</summary>
    public static int Repeats => Volatile.Read(ref _repeats);

    /// <summary>Gets the losses a test armed on purpose.</summary>
    public static int ArmedLosses => Volatile.Read(ref _armedLosses);

    /// <summary>Gets the losses no test armed. Each one failed its test.</summary>
    public static int UnarmedLosses => Volatile.Read(ref _unarmedLosses);

    /// <summary>Gets the lines shown for this harness.</summary>
    public IReadOnlyList<string> Lines => _lines;

    /// <summary>Gets every switch this harness made, in order.</summary>
    public IReadOnlyList<SwitchEvent> Events => _events;

    /// <summary>Gets the waits this harness made for a switch to show.</summary>
    public int HarnessWaits { get; private set; }

    /// <summary>Gets the read-only switches this harness repeated.</summary>
    public int HarnessRepeats { get; private set; }

    /// <summary>Gets one line that sums up the whole run.</summary>
    /// <returns>The line.</returns>
    public static string Summary() =>
        string.Create(CultureInfo.InvariantCulture, $"Read-only flag: {Switches} switches, {Waits} waits shown, {Repeats} switches repeated, {ArmedLosses} losses armed by tests, {UnarmedLosses} losses no test armed.");

    /// <summary>Notes a switch.</summary>
    /// <param name="readOnly">True for read-only, false for writable.</param>
    public void NoteSwitch(bool readOnly)
    {
        _events.Add(new SwitchEvent(TimeProvider.System.GetUtcNow().ToString("O", CultureInfo.InvariantCulture), readOnly ? "read-only" : "writable"));
        Interlocked.Increment(ref _switches);
    }

    /// <summary>Notes reads that did not agree after a switch.</summary>
    /// <param name="waits">How many.</param>
    public void NoteWaits(int waits)
    {
        HarnessWaits += waits;
        Interlocked.Add(ref _waits, waits);
    }

    /// <summary>Notes a repeated read-only switch.</summary>
    public void NoteRepeat()
    {
        HarnessRepeats++;
        Interlocked.Increment(ref _repeats);
    }

    /// <summary>Notes a loss.</summary>
    /// <param name="armed">True when a test armed it on purpose.</param>
    public static void NoteLoss(bool armed) => Interlocked.Increment(ref armed ? ref _armedLosses : ref _unarmedLosses);

    /// <summary>Shows one line in the test output and the diagnostic messages.</summary>
    /// <param name="line">The line.</param>
    public void Show(string line)
    {
        _lines.Add(line);
        TestContext.Current.SendDiagnosticMessage(line);
        TestContext.Current.TestOutputHelper?.WriteLine(line);
    }
}

/// <summary>
/// The one helper every tool test drives the tool through: a fake legacy restore and a migrated target, both throwaway
/// <c>CSPS_Test_{guid}</c> databases, a made-up <c>.bak</c> with a made-up restore receipt in a temp folder, and seams that point the tool at them.
/// The receipt follows the restore's table counts at every run, until a test overrides a count or the hash. Disposing drops both databases and
/// deletes the folder.
/// </summary>
/// <remarks>
/// The tool gets the restore through an unpooled connection, as in production. A database that closes itself when no connection is open can read
/// as writable when it starts up again, so the kit turns that setting off before the first read-only switch, and the harness also keeps one
/// connection open to the restore from its confirmed read-only switch until it switches back. Only <see cref="SwitchRestoreReadOnlyAsync"/> switches the restore to read-only.
/// </remarks>
internal sealed class ToolHarness : IAsyncDisposable
{
    private static readonly FlagViews LaggingViews = new(false, false, false, 1);

    private readonly FakeLegacyRestore _restore;
    private readonly CspsDatabase _target;
    private readonly string _folder;
    private readonly string _restoreConnection;
    private readonly Dictionary<string, long> _tableOverrides = new(StringComparer.Ordinal);
    private string _receiptHash;
    private readonly ReadOnlyFlagLog _log = new();
    private SqlConnection? _pin;
    private long _armedLosses;
    private int _armedLag;
    private int _loseAfterConfirm;
    private int _armedSwitchBackFailure;
    private Exception? _armedViewReadFailure;
    private int _readsBeforeViewReadFailure;
    private Exception? _armedReadOnlySwitchFailure;
    private int _switchesBeforeReadOnlySwitchFailure;
    private readonly List<ReadSpan> _reads = [];
    private bool _lossArmedForRun;
    private int _toolCalls;
    private bool _followRestore = true;

    private ToolHarness(FakeLegacyRestore restore, CspsDatabase target, ConfirmedPeople confirmed, string folder, string backupHash)
    {
        _restore = restore;
        _target = target;
        _folder = folder;
        _receiptHash = backupHash;
        _restoreConnection = new SqlConnectionStringBuilder(restore.ConnectionString) { Pooling = false }.ConnectionString;
        var files = new RunFiles(
            Path.Combine(folder, "fake.bak"),
            Path.Combine(folder, "fake-receipt.md"),
            backupHash[..16],
            Path.Combine(folder, "legacy-migration", "dry-run.txt"));
        Seams = new MigrationSeams(_restoreConnection, target.ConnectionString, TimeProvider.System, files)
        {
            ConfirmedPeople = confirmed,
            AllowedLocalTarget = target.DatabaseName,
            LocalDataSource = new SqlConnectionStringBuilder(target.ConnectionString).DataSource,
            RepositoryRoot = folder,
            PrivateReportFolder = Path.Combine(folder, "_local", "legacy-migration"),
            SummaryPath = Path.Combine(folder, "committed", "17-REHEARSAL-RECONCILIATION.md"),
            LiveSummaryPath = Path.Combine(folder, "committed", "17-RECONCILIATION-SUMMARY.md"),
        };
    }

    /// <summary>The people pairs of the fake restore as the "owner" confirmed them: three legacy users, none matched to staff.</summary>
    public static ConfirmedPeople FakeConfirmedPeople { get; } = new(
        [
            new ConfirmedPair("Legacy staff 1", false, PeopleMatchedBy.None, PeopleRoleCheck.NotApplicable, false, null),
            new ConfirmedPair("Legacy staff 2", false, PeopleMatchedBy.None, PeopleRoleCheck.NotApplicable, false, null),
            new ConfirmedPair("Legacy staff 3", false, PeopleMatchedBy.None, PeopleRoleCheck.NotApplicable, false, null),
        ],
        new PeopleCounts(0, 0, 0, 3, 0, 0, 0));

    /// <summary>The seams the tool runs with in this harness.</summary>
    public MigrationSeams Seams { get; private set; }

    /// <summary>The made-up backup file.</summary>
    public string BackupPath => Seams.Files.BackupPath;

    /// <summary>The made-up restore receipt.</summary>
    public string ReceiptPath => Seams.Files.ReceiptPath;

    /// <summary>The file a passing dry run writes.</summary>
    public string DryRunReceiptPath => Seams.Files.DryRunReceiptPath;

    /// <summary>The migrated target database, for tests that read or seed it.</summary>
    public CspsDatabase Target => _target;

    /// <summary>The fake legacy restore, for tests that read or change it. Its read-only and writable switches belong to the harness.</summary>
    internal FakeLegacyRestore Restore => _restore;

    /// <summary>The name of the fake legacy restore database.</summary>
    public string RestoreDatabaseName => new SqlConnectionStringBuilder(_restore.ConnectionString).InitialCatalog;

    /// <summary>The name of the migrated target database.</summary>
    public string TargetDatabaseName => _target.DatabaseName;

    /// <summary>Gets or sets how long a switch to read-only may wait for the three views to agree before it fails.</summary>
    public TimeSpan ConfirmationLimit { get; set; } = TimeSpan.FromSeconds(10);

    /// <summary>Gets or sets how long the views may disagree before the read-only switch is made again (shown and counted).</summary>
    public TimeSpan RepeatAfter { get; set; } = TimeSpan.FromMilliseconds(1500);

    /// <summary>Gets or sets the pause between two reads of the flag, whether the first one agreed or not.</summary>
    public TimeSpan ReadGap { get; set; } = TimeSpan.FromMilliseconds(100);

    /// <summary>Gets when each finished read of the last switch or confirm started and ended.</summary>
    public IReadOnlyList<ReadSpan> Reads => _reads;

    /// <summary>Gets how many times this harness repeated a read-only switch.</summary>
    public int Repeats => _log.HarnessRepeats;

    /// <summary>Gets a value indicating whether the connection held open to the restore is open.</summary>
    public bool PinIsOpen => _pin is { State: System.Data.ConnectionState.Open };

    /// <summary>Gets how many times this harness ran the tool.</summary>
    public int ToolCalls => _toolCalls;

    /// <summary>Gets the lines shown for this harness: waits, repeated switches and losses.</summary>
    public IReadOnlyList<string> FlagLines => _log.Lines;

    /// <summary>Gets every read-only and writable switch this harness made on its restore, in order, each with its time.</summary>
    public IReadOnlyList<SwitchEvent> Switches => _log.Events;

    /// <summary>Gets the reads this harness waited for after its switches until the views agreed.</summary>
    public int Waits => _log.HarnessWaits;

    /// <summary>Builds the fake restore and a migrated target. Both are dropped on disposal.</summary>
    /// <param name="confirmed">The people pairs the run treats as confirmed; the fake restore's own pairs when null.</param>
    /// <param name="keepTransfers">True to keep the two fake money transfers. Both of their people then need a matched account.</param>
    /// <returns>The ready harness.</returns>
    public static async Task<ToolHarness> CreateAsync(ConfirmedPeople? confirmed = null, bool keepTransfers = false)
    {
        var token = TestContext.Current.CancellationToken;
        var folder = Path.Combine(Path.GetTempPath(), "csps-harness-" + Guid.NewGuid().ToString("N"));
        var restore = await FakeLegacyRestore.CreateAsync(token);
        try
        {
            await MakeTheFakeRestoreImportableAsync(restore, keepTransfers, token);
            var target = await CspsDatabase.CreateAsync();
            Directory.CreateDirectory(folder);
            var backup = RandomNumberGenerator.GetBytes(4096);
            await File.WriteAllBytesAsync(Path.Combine(folder, "fake.bak"), backup, token);
            var harness = new ToolHarness(restore, target, confirmed ?? FakeConfirmedPeople, folder, Convert.ToHexStringLower(SHA256.HashData(backup)));
            await harness.WriteReceiptAsync(token);
            return harness;
        }
        catch
        {
            await restore.DisposeAsync();
            DeleteFolder(folder);
            throw;
        }
    }

    // The standard fake stores the order totals before the discount, and its second order uses the second order type. The tool refuses both
    // (15 D-06, 15 D-41), so the harness corrects them here and leaves the shared kit as it is. The default people have no account, so the
    // two transfers between them go too, unless a test keeps them (17 D-36).
    private static async Task MakeTheFakeRestoreImportableAsync(FakeLegacyRestore restore, bool keepTransfers, CancellationToken token)
    {
        await restore.ExecuteTestSqlAsync(string.Create(CultureInfo.InvariantCulture, $"UPDATE [Orders] SET [TotalAmount] = {FakeAmounts.FirstOrderTotal} WHERE [OrderId] = 1"), token);
        await restore.ExecuteTestSqlAsync(string.Create(CultureInfo.InvariantCulture, $"UPDATE [Orders] SET [TotalAmount] = {FakeAmounts.SecondOrderTotal}, [OrderTypeId] = 1 WHERE [OrderId] = 2"), token);
        if (!keepTransfers)
        {
            await restore.ExecuteTestSqlAsync("DELETE FROM [MoneyTransfers]", token);
        }
    }

    /// <summary>True when the database named by the connection string can be reached.</summary>
    /// <param name="connectionString">The connection string of a throwaway database.</param>
    /// <returns>Whether the database exists.</returns>
    public static async Task<bool> CanConnectAsync(string connectionString)
    {
        var options = new DbContextOptionsBuilder<DbContext>().UseSqlServer(new SqlConnectionStringBuilder(connectionString) { Pooling = false }.ConnectionString).Options;
        var context = new DbContext(options);
        await using (context)
        {
            return await context.Database.CanConnectAsync(TestContext.Current.CancellationToken);
        }
    }

    /// <summary>
    /// Runs the tool in process with these seams and captured writers, on a read-only restore as in production. The restore is writable again
    /// afterwards, so a test can change it between runs.
    /// </summary>
    /// <param name="args">The command-line arguments.</param>
    /// <returns>The exit code and what was written.</returns>
    public Task<ToolRun> RunAsync(params string[] args) => OnReadOnlyRestoreAsync(() => RunOnReadOnlyRestoreAsync(args));

    /// <summary>Runs the tool like <see cref="RunAsync"/> but leaves the restore as it is, writable, for tests of what the tool does about that.</summary>
    /// <param name="args">The command-line arguments.</param>
    /// <returns>The exit code and what was written.</returns>
    public Task<ToolRun> RunOnWritableRestoreAsync(params string[] args) => RunRawAsync(args);

    private async Task<ToolRun> OnReadOnlyRestoreAsync(Func<Task<ToolRun>> run)
    {
        var token = TestContext.Current.CancellationToken;
        await SwitchRestoreReadOnlyAsync(token);
        ToolRun result;
        try
        {
            result = await run();
        }
        catch (Exception)
        {
            await SwitchBackAfterFailureAsync(token);
            throw;
        }

        await SwitchBackAsync(token);
        return result;
    }

    private async Task SwitchBackAsync(CancellationToken token)
    {
        await SwitchRestoreWritableAsync(token);
        if (Interlocked.Exchange(ref _armedSwitchBackFailure, 0) == 1)
        {
            throw new InvalidOperationException("The switch back was refused by the test.");
        }
    }

    // The run already failed, so an error here is shown as a line and the run's own error stays the one the test sees.
    private async Task SwitchBackAfterFailureAsync(CancellationToken token)
    {
        try
        {
            await SwitchBackAsync(token);
        }
        catch (Exception error) when (error is not OperationCanceledException)
        {
            _log.Show($"Switch back failed: {Stamp()} error={error.GetType().Name}");
        }
    }

    // The tool runs once. A run that ends refused as not read-only on a restore the harness had confirmed is a loss: it fails the test that saw
    // it, at once, with the line.
    private async Task<ToolRun> RunOnReadOnlyRestoreAsync(string[] args, MigrationSeams? seams = null)
    {
        var run = await RunRawAsync(args, seams);
        await FailOnLostFlagAsync(run, TestContext.Current.CancellationToken);
        return run;
    }

    /// <summary>
    /// Marks the restore read-only and waits until the three views of the flag agree twice in a row. A read that does not agree is a shown
    /// wait; when the views still disagree after <see cref="RepeatAfter"/> the switch is made again (shown and counted), and after
    /// <see cref="ConfirmationLimit"/> the switch fails with the line. A connection stays open to the restore until it is switched back.
    /// </summary>
    /// <param name="token">Cancels the switch.</param>
    /// <returns>A task that completes when the flag is confirmed.</returns>
    public async Task SwitchRestoreReadOnlyAsync(CancellationToken token)
    {
        _lossArmedForRun = false;
        var (timedOut, last, waits, repeats) = await WaitForAgreementAsync(isSwitch: true, token);
        if (timedOut)
        {
            var failure = $"The harness could not mark the fake restore read-only within {ConfirmationLimit.TotalSeconds.ToString("0.###", CultureInfo.InvariantCulture)} s{(last.FreshRows == 1 ? string.Empty : $", it showed {last.FreshRows.ToString(CultureInfo.InvariantCulture)} catalog rows")} ({Detail(last)}, waits={waits.ToString(CultureInfo.InvariantCulture)}, repeats={repeats.ToString(CultureInfo.InvariantCulture)}).";
            _log.Show(failure);
            throw new InvalidOperationException(failure);
        }

        if (waits > 0)
        {
            _log.Show($"Read-only switch showed after {waits.ToString(CultureInfo.InvariantCulture)} waits and {repeats.ToString(CultureInfo.InvariantCulture)} repeated switches ({Detail(last)}).");
        }

        if (Interlocked.Read(ref _armedLosses) > 0)
        {
            Interlocked.Decrement(ref _armedLosses);
            _lossArmedForRun = true;
            await SwitchRestoreWritableAsync(token);
        }
    }

    /// <summary>Makes the restore writable again and closes the connection held open to it.</summary>
    /// <param name="token">Cancels the switch.</param>
    /// <returns>A task that completes when the restore is writable.</returns>
    public async Task SwitchRestoreWritableAsync(CancellationToken token)
    {
        await ClosePinAsync();
        _log.NoteSwitch(readOnly: false);
        await _restore.MakeWritableAsync(token);
    }

    /// <summary>Makes the restore writable on purpose, so the next run sees a lost flag. Test-only; the loss is counted as armed.</summary>
    /// <param name="token">Cancels the switch.</param>
    /// <returns>A task that completes when the restore is writable.</returns>
    public async Task LoseTheFlagOnPurposeAsync(CancellationToken token)
    {
        await SwitchRestoreWritableAsync(token);
        _lossArmedForRun = true;
    }

    // The wait of a switch and of the confirm before a direct run: two agreeing reads in a row, a gap apart. A switch also repeats itself when the
    // views stay behind; a confirm does not. An error in a read or in the switch is shown as one line and rethrown unchanged.
    private async Task<Agreement> WaitForAgreementAsync(bool isSwitch, CancellationToken token)
    {
        _reads.Clear();
        var step = "read";
        FlagViews? last = null;
        var waits = 0;
        var repeats = 0;
        try
        {
            if (isSwitch)
            {
                step = "switch";
                await MakeReadOnlyAndPinAsync(token);
                step = "read";
            }

            var clock = Stopwatch.StartNew();
            var agreeing = 0;
            while (agreeing < 2)
            {
                var start = TimeProvider.System.GetUtcNow();
                last = await ReadOnceAsync(token);
                _reads.Add(new ReadSpan(start, TimeProvider.System.GetUtcNow()));
                if (last.AllReadOnly)
                {
                    agreeing++;
                    if (agreeing < 2)
                    {
                        await Task.Delay(ReadGap, token);
                    }

                    continue;
                }

                agreeing = 0;
                waits++;
                if (clock.Elapsed > ConfirmationLimit)
                {
                    _log.NoteWaits(waits);
                    return new Agreement(true, last, waits, repeats);
                }

                if (isSwitch && clock.Elapsed > RepeatAfter * (repeats + 1))
                {
                    repeats++;
                    _log.NoteRepeat();
                    step = "switch";
                    await MakeReadOnlyAndPinAsync(token);
                    step = "read";
                }

                await Task.Delay(ReadGap, token);
            }
        }
        catch (Exception error) when (error is not OperationCanceledException)
        {
            _log.NoteWaits(waits);
            _log.Show(ErrorLine(step, last, waits, repeats, error));
            throw;
        }

        _log.NoteWaits(waits);
        return new Agreement(false, last!, waits, repeats);
    }

    private async Task<FlagViews> ReadOnceAsync(CancellationToken token)
    {
        if (Volatile.Read(ref _armedViewReadFailure) is not null && Interlocked.Decrement(ref _readsBeforeViewReadFailure) < 0
            && Interlocked.Exchange(ref _armedViewReadFailure, null) is { } failure)
        {
            throw failure;
        }

        return TakeArmedLag() ? LaggingViews : await ReadViewsAsync(token);
    }

    // Only the error's type name goes into the line, never its message.
    private string ErrorLine(string step, FlagViews? last, int waits, int repeats, Exception error)
    {
        var views = last is null
            ? "views=none"
            : string.Create(CultureInfo.InvariantCulture, $"master={last.Master} own={last.Own} fresh={last.Fresh} fresh-rows={last.FreshRows}");
        return string.Create(CultureInfo.InvariantCulture, $"Read-only flag {step} failed: {Stamp()} {views} waits={waits} repeats={repeats} error={error.GetType().Name}");
    }

    private string Stamp() =>
        string.Create(
            CultureInfo.InvariantCulture,
            $"time={TimeProvider.System.GetUtcNow().ToString("O", CultureInfo.InvariantCulture)} test=\"{TestContext.Current.Test?.TestDisplayName ?? "none"}\" database={RestoreDatabaseName}");

    private sealed record Agreement(bool TimedOut, FlagViews Last, int Waits, int Repeats);

    // The switch and the connection kept open after it. The switch closes every connection to the restore, so the new one opens afterwards.
    private async Task MakeReadOnlyAndPinAsync(CancellationToken token)
    {
        await ClosePinAsync();
        if (Volatile.Read(ref _armedReadOnlySwitchFailure) is not null && Interlocked.Decrement(ref _switchesBeforeReadOnlySwitchFailure) < 0
            && Interlocked.Exchange(ref _armedReadOnlySwitchFailure, null) is { } failure)
        {
            throw failure;
        }

        _log.NoteSwitch(readOnly: true);
        await _restore.MakeReadOnlyAsync(token);
        _pin = new SqlConnection(_restoreConnection);
        await _pin.OpenAsync(token);
    }

    private async Task ClosePinAsync()
    {
        if (_pin is { } pin)
        {
            _pin = null;
            await pin.DisposeAsync();
        }
    }

    private bool TakeArmedLag()
    {
        if (Volatile.Read(ref _armedLag) <= 0)
        {
            return false;
        }

        if (_armedLag != int.MaxValue)
        {
            _armedLag--;
        }

        return true;
    }

    /// <summary>
    /// Reads the three views of the flag, apart from each other: the master database, the restore's own connection as the tool reads it, and a
    /// fresh unpooled connection to the restore with how many catalog rows it saw.
    /// </summary>
    /// <param name="token">Cancels the reads.</param>
    /// <returns>The three views.</returns>
    public async Task<FlagViews> ReadViewsAsync(CancellationToken token)
    {
        var master = (await CatalogFactsAsync(RestoreDatabaseName)).IsReadOnly;
        var own = (await RestoreFacts.ReadAsync(_restoreConnection, token)).IsReadOnly;
        var context = DiscoveryDbContext.Open(_restoreConnection);
        await using (context.ConfigureAwait(false))
        {
            var name = RestoreDatabaseName;
            var rows = await context.CatalogDatabases
                .Where(row => row.Name == name)
                .Select(static row => row.IsReadOnly)
                .Take(3)
                .ToListAsync(token);
            return new FlagViews(master, own, rows.Count == 1 && rows[0], rows.Count);
        }
    }

    // One line of plain name=value fields: the time, the test, the made-up database name, the three views and the last three switches.
    private string Detail(FlagViews views)
    {
        var test = TestContext.Current.Test?.TestDisplayName ?? "none";
        var recent = string.Join(';', _log.Events.TakeLast(3).Select(static e => e.Direction + "@" + e.Utc));
        return string.Create(
            CultureInfo.InvariantCulture,
            $"time={TimeProvider.System.GetUtcNow().ToString("O", CultureInfo.InvariantCulture)} test=\"{test}\" database={RestoreDatabaseName} master={views.Master} own={views.Own} fresh={views.Fresh} fresh-rows={views.FreshRows} switches={recent}");
    }

    // The restore was confirmed read-only and the tool still refused it as not read-only: the test fails here with the line.
    private async Task FailOnLostFlagAsync(ToolRun run, CancellationToken token)
    {
        if (run.ExitCode == Program.Refused && run.Error.Contains(RunGuard.NotReadOnly, StringComparison.Ordinal))
        {
            await FailLostAsync(await ReadViewsAsync(token));
        }
    }

    private Task FailLostAsync(FlagViews views)
    {
        var armed = _lossArmedForRun;
        _lossArmedForRun = false;
        var line = Detail(views) + (armed ? " armed by the test" : string.Empty);
        ReadOnlyFlagLog.NoteLoss(armed);
        _log.Show("Read-only flag lost: " + line);
        throw new InvalidOperationException("The read-only flag of the fake restore was lost after the harness confirmed it (" + line + ").");
    }

    /// <summary>
    /// Makes the restore read as writable right after each of the next read-only switches is confirmed, so the tool sees a loss. Test-only. The
    /// loss fails the test that saw it; a test that arms one expects that failure.
    /// </summary>
    /// <param name="times">How many of the next read-only switches are lost.</param>
    public void ArmReadOnlyLoss(int times) => Interlocked.Exchange(ref _armedLosses, times);

    /// <summary>Makes the restore writable right after the next direct run's confirm, so the tool refuses it and the loss check fires. Test-only; the loss is counted as armed.</summary>
    public void ArmLossAfterTheNextConfirm() => Volatile.Write(ref _loseAfterConfirm, 1);

    /// <summary>Makes the next switch back after a run fail once the restore is writable again. Test-only.</summary>
    public void ArmSwitchBackFailure() => Volatile.Write(ref _armedSwitchBackFailure, 1);

    /// <summary>Makes a read of the views in a switch or confirm throw this error. Test-only.</summary>
    /// <param name="error">The error to throw.</param>
    /// <param name="afterReads">How many reads end normally first.</param>
    public void ArmViewReadFailure(Exception error, int afterReads = 0)
    {
        Volatile.Write(ref _readsBeforeViewReadFailure, afterReads);
        Volatile.Write(ref _armedViewReadFailure, error);
    }

    /// <summary>Makes a switch to read-only throw this error before it is sent. Test-only.</summary>
    /// <param name="error">The error to throw.</param>
    /// <param name="afterSwitches">How many read-only switches are sent normally first.</param>
    public void ArmReadOnlySwitchFailure(Exception error, int afterSwitches = 0)
    {
        Volatile.Write(ref _switchesBeforeReadOnlySwitchFailure, afterSwitches);
        Volatile.Write(ref _armedReadOnlySwitchFailure, error);
    }

    /// <summary>Makes the next reads of the flag report a lag without touching the database. Test-only; <see cref="int.MaxValue"/> never ends.</summary>
    /// <param name="reads">How many of the next reads lag.</param>
    public void ArmReadLag(int reads) => Volatile.Write(ref _armedLag, reads);

    /// <summary>Reads the read-only flag and the create date of a database from the master database with LINQ over the catalog, apart from the code under test.</summary>
    /// <param name="database">The database name.</param>
    /// <returns>The flag and the create date.</returns>
    public async Task<(bool IsReadOnly, DateTime CreateDate)> CatalogFactsAsync(string database)
    {
        var master = new SqlConnectionStringBuilder(_restore.ConnectionString) { InitialCatalog = "master", Pooling = false }.ConnectionString;
        var context = DiscoveryDbContext.Open(master);
        await using (context.ConfigureAwait(false))
        {
            var rows = await context.CatalogDatabases
                .Where(row => row.Name == database)
                .Select(static row => new { row.IsReadOnly, row.CreateDate })
                .ToListAsync(TestContext.Current.CancellationToken);
            rows.Count.ShouldBe(1);
            return (rows[0].IsReadOnly, rows[0].CreateDate);
        }
    }

    private async Task<ToolRun> RunRawAsync(string[] args, MigrationSeams? seams = null)
    {
        if (_followRestore)
        {
            await WriteReceiptAsync(TestContext.Current.CancellationToken);
        }

        return await CallToolAsync(args, seams ?? Seams, TestContext.Current.CancellationToken);
    }

    private async Task<ToolRun> CallToolAsync(string[] args, MigrationSeams seams, CancellationToken token)
    {
        _toolCalls++;
        using var output = new StringWriter();
        using var error = new StringWriter();
        var exit = await Program.RunAsync(args, seams, output, error, token);
        return new ToolRun(exit, output.ToString(), error.ToString());
    }

    /// <summary>
    /// Runs the tool once, as it is, on the restore a test left read-only (after <see cref="PrepareRealRunAsync"/>). The flag is confirmed right before
    /// the call; a flag that is not read-only fails the test with the line, and so does a tool that reports the loss afterwards.
    /// </summary>
    /// <param name="seams">Builds the seams for this call, so a test can give each call its own clock or token source.</param>
    /// <param name="args">The command-line arguments.</param>
    /// <param name="token">Cancels the call.</param>
    /// <returns>The exit code and what was written.</returns>
    public async Task<ToolRun> RunDirectAsync(Func<MigrationSeams> seams, string[] args, CancellationToken token)
    {
        ArgumentNullException.ThrowIfNull(seams);

        await ConfirmStillReadOnlyAsync(token);
        if (Interlocked.Exchange(ref _loseAfterConfirm, 0) == 1)
        {
            await LoseTheFlagOnPurposeAsync(token);
        }

        var run = await CallToolAsync(args, seams(), token);
        await FailOnLostFlagAsync(run, TestContext.Current.CancellationToken);
        return run;
    }

    // Two agreeing reads, like a switch but with no repeat: a flag that never agrees within the limit is a loss.
    private async Task ConfirmStillReadOnlyAsync(CancellationToken token)
    {
        var (timedOut, last, waits, _) = await WaitForAgreementAsync(isSwitch: false, token);
        if (timedOut)
        {
            await FailLostAsync(last);
        }

        if (waits > 0)
        {
            _log.Show($"Read-only confirm showed after {waits.ToString(CultureInfo.InvariantCulture)} waits ({Detail(last)}).");
        }
    }

    /// <summary>Runs the tool on a read-only restore with other seams than the harness's, such as another target, and makes the restore writable again.</summary>
    /// <param name="seams">The seams to run with.</param>
    /// <param name="args">The command-line arguments.</param>
    /// <returns>The exit code and what was written.</returns>
    public Task<ToolRun> RunWithSeamsOnReadOnlyRestoreAsync(MigrationSeams seams, params string[] args) =>
        OnReadOnlyRestoreAsync(() => RunOnReadOnlyRestoreAsync(args, seams));

    /// <summary>Drops the target and builds it again under the same name, so it holds the same schema and a new create date.</summary>
    /// <returns>A task that completes when the new database is migrated.</returns>
    public async Task RebuildTargetAsync()
    {
        await _target.DisposeAsync();
        await _target.InitializeAsync();
    }

    /// <summary>Makes the committed prefix match the backup as it is, while the receipt names a different hash.</summary>
    /// <returns>A task that completes when the receipt is written.</returns>
    public async Task PrefixMatchesTheBackupButTheReceiptNamesAnotherHashAsync()
    {
        var actual = await HashOfBackupAsync();
        _receiptHash = Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes("another backup")));
        Seams = Seams with { Files = Seams.Files with { ExpectedHashPrefix = actual[..16] } };
        await WriteReceiptAsync(TestContext.Current.CancellationToken);
    }

    /// <summary>Runs the <c>dry-run</c> verb.</summary>
    /// <returns>The exit code and what was written.</returns>
    public Task<ToolRun> DryRunAsync() => RunAsync("dry-run");

    /// <summary>The folder the private report goes into, inside a <c>_local</c> segment of the temp folder.</summary>
    public string PrivateReportFolder => Seams.PrivateReportFolder;

    /// <summary>The file the committed summary of a rehearsal goes to, in the temp folder.</summary>
    public string SummaryPath => Seams.SummaryPath;

    /// <summary>The file the committed summary of a live run goes to, in the temp folder.</summary>
    public string LiveSummaryPath => Seams.LiveSummaryPath;

    /// <summary>Runs the <c>reconcile</c> verb. It does not need a read-only restore, so the restore is left as it is.</summary>
    /// <param name="extraArgs">Arguments after the verb.</param>
    /// <returns>The exit code and what was written.</returns>
    public Task<ToolRun> ReconcileAsync(params string[] extraArgs) => RunRawAsync(["reconcile", .. extraArgs]);

    /// <summary>Runs the tool with other seams than the harness's, with captured writers, and no change to the restore.</summary>
    /// <param name="seams">The seams to run with.</param>
    /// <param name="args">The command-line arguments.</param>
    /// <returns>The exit code and what was written.</returns>
    public static async Task<ToolRun> RunWithSeamsAsync(MigrationSeams seams, params string[] args)
    {
        using var output = new StringWriter();
        using var error = new StringWriter();
        var exit = await Program.RunAsync(args, seams, output, error, TestContext.Current.CancellationToken);
        return new ToolRun(exit, output.ToString(), error.ToString());
    }

    /// <summary>Counts the orders in the target, soft-deleted ones included.</summary>
    /// <returns>The number of orders.</returns>
    public async Task<int> OrderCountAsync()
    {
        var context = _target.CreateContext();
        await using (context.ConfigureAwait(false))
        {
            return await context.Orders.AsNoTracking().IgnoreQueryFilters().CountAsync(TestContext.Current.CancellationToken);
        }
    }

    /// <summary>
    /// Runs the <c>import</c> verb with extra arguments as the owner would: a dry run goes first (its result is not looked at, so a refusal
    /// shows in the import too). Use <see cref="RunAsync"/> to run the verb alone.
    /// </summary>
    /// <param name="extraArgs">Arguments after the verb.</param>
    /// <returns>The exit code and what was written.</returns>
    public async Task<ToolRun> ImportAsync(params string[] extraArgs)
    {
        _ = await RunAsync("dry-run");
        return await RunAsync(["import", .. extraArgs]);
    }

    /// <summary>
    /// Marks the restore read-only and runs a dry run that must pass, so a real run may follow with these seams. The restore stays read-only,
    /// and the flag is confirmed again at the end, until the next harness run, so a test can call <see cref="RunDirectAsync"/> itself.
    /// </summary>
    /// <returns>A task that completes when the receipt of the dry run is saved.</returns>
    public async Task PrepareRealRunAsync()
    {
        var token = TestContext.Current.CancellationToken;
        await SwitchRestoreReadOnlyAsync(token);
        var dry = await RunOnReadOnlyRestoreAsync(["dry-run"]);
        dry.ExitCode.ShouldBe(Program.Succeeded, dry.Error);
        await ConfirmStillReadOnlyAsync(token);
    }

    /// <summary>Changes one byte of the made-up backup, so it is no longer the file the receipt names.</summary>
    /// <returns>A task that completes when the file is changed.</returns>
    public async Task CorruptBackupAsync()
    {
        var bytes = await File.ReadAllBytesAsync(BackupPath, TestContext.Current.CancellationToken);
        bytes[10] ^= 0xFF;
        await File.WriteAllBytesAsync(BackupPath, bytes, TestContext.Current.CancellationToken);
    }

    /// <summary>Deletes the made-up restore receipt and stops the harness from writing it again.</summary>
    public void DeleteReceipt()
    {
        _followRestore = false;
        File.Delete(ReceiptPath);
    }

    /// <summary>Writes the receipt with the hash of the backup as it is now, while the committed prefix stays the old one.</summary>
    /// <returns>A task that completes when the receipt is written.</returns>
    public async Task ReceiptNamesTheCurrentBackupAsync()
    {
        _receiptHash = await HashOfBackupAsync();
        await WriteReceiptAsync(TestContext.Current.CancellationToken);
    }

    /// <summary>Replaces the backup with other bytes and makes the receipt and the committed prefix name it, so every source check still passes.</summary>
    /// <returns>A task that completes when all three agree.</returns>
    public async Task ReplaceBackupWithAnotherVerifiedOneAsync()
    {
        await File.WriteAllBytesAsync(BackupPath, RandomNumberGenerator.GetBytes(4096), TestContext.Current.CancellationToken);
        _receiptHash = await HashOfBackupAsync();
        Seams = Seams with { Files = Seams.Files with { ExpectedHashPrefix = _receiptHash[..16] } };
        await WriteReceiptAsync(TestContext.Current.CancellationToken);
    }

    /// <summary>Makes the receipt say a table has another row count than the restore.</summary>
    /// <param name="table">The table as <c>Schema.Table</c>.</param>
    /// <param name="rows">The count the receipt shows.</param>
    /// <returns>A task that completes when the receipt is written.</returns>
    public async Task ReceiptShowsRowsAsync(string table, long rows)
    {
        _tableOverrides[table] = rows;
        await WriteReceiptAsync(TestContext.Current.CancellationToken);
    }

    /// <summary>Writes the made-up receipt in the shape <c>Restore-LegacyReceipt.ps1</c> writes: the hash, the total and every table with its count.</summary>
    /// <param name="cancellationToken">Cancels the write.</param>
    /// <returns>A task that completes when the file is written.</returns>
    public async Task WriteReceiptAsync(CancellationToken cancellationToken)
    {
        var facts = await RestoreFacts.ReadAsync(_restoreConnection, cancellationToken);
        var tables = facts.TableRows.ToDictionary(static row => row.Key, static row => row.Value, StringComparer.Ordinal);
        foreach (var (name, rows) in _tableOverrides)
        {
            tables[name] = rows;
        }

        var text = new StringBuilder()
            .AppendLine("# Legacy database restore receipt")
            .AppendLine()
            .AppendLine("| Item | Value |")
            .AppendLine("|---|---|")
            .AppendLine("| .bak file name | fake.bak |")
            .AppendLine("| .bak SHA-256 | " + _receiptHash + " |")
            .AppendLine(string.Create(CultureInfo.InvariantCulture, $"| Tables | {tables.Count} |"))
            .AppendLine("| Total rows | " + tables.Values.Sum().ToString("N0", CultureInfo.InvariantCulture) + " |")
            .AppendLine()
            .AppendLine("## Tables")
            .AppendLine()
            .AppendLine("| Schema.Table | Rows |")
            .AppendLine("|---|---:|");
        foreach (var (name, rows) in tables.OrderBy(static row => row.Key, StringComparer.Ordinal))
        {
            text.AppendLine("| " + name + " | " + rows.ToString("N0", CultureInfo.InvariantCulture) + " |");
        }

        await File.WriteAllTextAsync(ReceiptPath, text.ToString(), new UTF8Encoding(false), cancellationToken);
    }

    public async ValueTask DisposeAsync()
    {
        await ClosePinAsync();
        await _target.DisposeAsync();
        await _restore.DisposeAsync();
        DeleteFolder(_folder);
    }

    private static void DeleteFolder(string folder)
    {
        if (Directory.Exists(folder))
        {
            Directory.Delete(folder, recursive: true);
        }
    }

    private async Task<string> HashOfBackupAsync() =>
        Convert.ToHexStringLower(SHA256.HashData(await File.ReadAllBytesAsync(BackupPath, TestContext.Current.CancellationToken)));
}

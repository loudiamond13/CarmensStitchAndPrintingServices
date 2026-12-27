using System.Globalization;
using Csps.Application.Security;
using Csps.Infrastructure.Identity;
using Csps.Legacy.Shared.People;
using Csps.LegacyMigration.Guards;
using Csps.LegacyMigration.Importing;
using Csps.LegacyMigration.Reports;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Time.Testing;

namespace Csps.LegacyMigration.Tests;

/// <summary>
/// 16 D-06 and D-51: a real run needs a passing dry run from the last hour on the same backup, target, rows still to import and matched staff
/// accounts. The receipt is five fixed lines of a time, hashes and the target identity. Made-up data only.
/// </summary>
public sealed class DryRunReceiptTests
{
    private const string FakeLegacyEmail = "sentinel-3@example.invalid";

    private static readonly string[] Words = ["SENTINEL", "Sample", "Club discount", "example.invalid", "Data Source", "Server=", "Password", "User Id", "Integrated"];

    private static readonly string[] Keys = ["passed-at-utc=", "backup-sha256=", "target=", "plan-hash=", "staff-fingerprint="];

    // A hash is a long run of hex characters and a time holds a seven-digit fraction, so the amounts are looked for as whole numbers
    // in the text without the hashes.
    private static void ReceiptHoldsNoSecret(string text)
    {
        foreach (var word in Words)
        {
            text.ShouldNotContain(word, Case.Insensitive);
        }

        var withoutHashes = FakeAmounts.WithoutHashes(text);
        foreach (var amount in FakeAmounts.All)
        {
            FakeAmounts.HoldsWholeNumber(withoutHashes, amount).ShouldBeFalse($"The receipt holds the amount {amount}.");
        }
    }

    [Fact]
    public async Task APassingDryRunWritesTheReceiptAndAnImportWithinTheHourPasses()
    {
        var harness = await ToolHarness.CreateAsync();
        await using (harness)
        {
            File.Exists(harness.DryRunReceiptPath).ShouldBeFalse();

            await harness.PrepareRealRunAsync();

            File.Exists(harness.DryRunReceiptPath).ShouldBeTrue("The dry run creates the receipt and its folder.");
            var import = await harness.RunAsync("import");

            import.ExitCode.ShouldBe(Program.Succeeded, import.Error);
        }
    }

    [Fact]
    public async Task AnImportWithNoReceiptIsRefusedAndWritesNothing()
    {
        var harness = await ToolHarness.CreateAsync();
        await using (harness)
        {
            var import = await harness.RunAsync("import");

            AssertRefused(import, RunGuard.NoFreshDryRun);
            (await OrderCountAsync(harness)).ShouldBe(0);
        }
    }

    [Fact]
    public async Task AFailingDryRunLeavesNoReceipt()
    {
        var harness = await ToolHarness.CreateAsync();
        await using (harness)
        {
            await harness.CorruptBackupAsync();

            var dry = await harness.DryRunAsync();

            dry.ExitCode.ShouldBe(Program.Refused);
            File.Exists(harness.DryRunReceiptPath).ShouldBeFalse();
        }
    }

    [Theory]
    [InlineData(59, true)]
    [InlineData(60, true)]
    [InlineData(61, false)]
    public async Task TheReceiptCountsForSixtyMinutes(int minutes, bool passes)
    {
        var harness = await ToolHarness.CreateAsync();
        await using (harness)
        {
            var clock = new FakeTimeProvider(TimeProvider.System.GetUtcNow());
            var seams = harness.Seams with { Time = clock };
            var dry = await harness.RunWithSeamsOnReadOnlyRestoreAsync(seams, "dry-run");
            dry.ExitCode.ShouldBe(Program.Succeeded, dry.Error);

            clock.Advance(TimeSpan.FromMinutes(minutes));
            var import = await harness.RunWithSeamsOnReadOnlyRestoreAsync(seams, "import");

            if (passes)
            {
                import.ExitCode.ShouldBe(Program.Succeeded, import.Error);
            }
            else
            {
                AssertRefused(import, RunGuard.NoFreshDryRun);
                (await OrderCountAsync(harness)).ShouldBe(0);
            }
        }
    }

    [Fact]
    public async Task AReceiptFromTheFutureIsRefused()
    {
        var harness = await ToolHarness.CreateAsync();
        await using (harness)
        {
            var now = TimeProvider.System.GetUtcNow();
            (await harness.RunWithSeamsOnReadOnlyRestoreAsync(harness.Seams with { Time = new FakeTimeProvider(now.AddMinutes(5)) }, "dry-run")).ExitCode.ShouldBe(Program.Succeeded);

            var import = await harness.RunWithSeamsOnReadOnlyRestoreAsync(harness.Seams with { Time = new FakeTimeProvider(now) }, "import");

            AssertRefused(import, RunGuard.NoFreshDryRun);
        }
    }

    [Fact]
    public async Task AnImportOnAnotherBackupThanTheDryRunReadIsRefused()
    {
        var harness = await ToolHarness.CreateAsync();
        await using (harness)
        {
            await harness.PrepareRealRunAsync();
            await harness.ReplaceBackupWithAnotherVerifiedOneAsync();

            var import = await harness.RunAsync("import");

            AssertRefused(import, RunGuard.NoFreshDryRun);
            (await OrderCountAsync(harness)).ShouldBe(0);
        }
    }

    [Fact]
    public async Task AnImportOnAnotherTargetThanTheDryRunWasOnIsRefused()
    {
        var harness = await ToolHarness.CreateAsync();
        await using (harness)
        {
            await harness.PrepareRealRunAsync();
            var other = await Csps.Testing.CspsDatabase.CreateAsync();
            await using (other)
            {
                var seams = harness.Seams with { LocalTargetConnection = other.ConnectionString, AllowedLocalTarget = other.DatabaseName };

                var run = await harness.RunWithSeamsOnReadOnlyRestoreAsync(seams, "import");

                AssertRefused(run, RunGuard.NoFreshDryRun);
            }
        }
    }

    [Fact]
    public async Task AnImportAfterTheTargetChangedSinceTheDryRunIsRefusedUntilANewDryRun()
    {
        var harness = await ToolHarness.CreateAsync();
        await using (harness)
        {
            await harness.PrepareRealRunAsync();
            var first = await harness.RunAsync("import", "--stop-after-orders", "1");
            first.ExitCode.ShouldBe(Program.Succeeded, first.Error);
            (await OrderCountAsync(harness)).ShouldBe(1);

            var second = await harness.RunAsync("import");

            AssertRefused(second, RunGuard.NoFreshDryRun);
            (await OrderCountAsync(harness)).ShouldBe(1);

            var finished = await harness.ImportAsync();

            finished.ExitCode.ShouldBe(Program.Succeeded, finished.Error);
            (await OrderCountAsync(harness)).ShouldBe(3);
        }
    }

    [Fact]
    public async Task AnImportAfterTheOldTransfersWereAddedSinceTheDryRunIsRefusedUntilANewDryRun()
    {
        var harness = await TransferResumeTests.CreateAsync();
        await using (harness)
        {
            await harness.PrepareRealRunAsync();
            await TransferResumeTests.PlantAsync(harness, 2);

            var import = await harness.RunAsync("import");

            AssertRefused(import, RunGuard.NoFreshDryRun);
            (await OrderCountAsync(harness)).ShouldBe(0);

            var finished = await harness.ImportAsync();

            finished.ExitCode.ShouldBe(Program.Succeeded, finished.Error);
            finished.Output.ShouldContain("Money transfers: 0 imported, 2 skipped.");
            (await OrderCountAsync(harness)).ShouldBe(3);
        }
    }

    [Fact]
    public async Task ADifferentStaffAccountInTheSamePlaceIsRefusedAfterTheDryRun()
    {
        var harness = await ToolHarness.CreateAsync(new ConfirmedPeople([Unmatched(1), Unmatched(2), Matched(3)], new PeopleCounts(0, 1, 0, 2, 0, 0, 0)));
        await using (harness)
        {
            await AddAdminAsync(harness, FakeLegacyEmail);
            await harness.PrepareRealRunAsync();
            await RenameAccountAsync(harness, FakeLegacyEmail, "moved@example.invalid");
            await AddAdminAsync(harness, FakeLegacyEmail);

            var import = await harness.RunAsync("import");

            AssertRefused(import, RunGuard.StaffChanged);
            import.Error.ShouldNotContain(FakeLegacyEmail);
            (await OrderCountAsync(harness)).ShouldBe(0);
        }
    }

    [Fact]
    public async Task TheSameStaffAccountPassesAfterTheDryRun()
    {
        var harness = await ToolHarness.CreateAsync(new ConfirmedPeople([Unmatched(1), Unmatched(2), Matched(3)], new PeopleCounts(0, 1, 0, 2, 0, 0, 0)));
        await using (harness)
        {
            await AddAdminAsync(harness, FakeLegacyEmail);
            await harness.PrepareRealRunAsync();

            var import = await harness.RunAsync("import");

            import.ExitCode.ShouldBe(Program.Succeeded, import.Error);
        }
    }

    [Fact]
    public async Task TheReceiptHoldsExactlyTheFiveKeysAndNothingFromTheRestoreOrTheConnection()
    {
        var harness = await ToolHarness.CreateAsync();
        await using (harness)
        {
            await harness.PrepareRealRunAsync();

            var text = await File.ReadAllTextAsync(harness.DryRunReceiptPath, TestContext.Current.CancellationToken);

            var lines = text.Split('\n', StringSplitOptions.RemoveEmptyEntries);
            lines.Length.ShouldBe(Keys.Length);
            for (var index = 0; index < Keys.Length; index++)
            {
                lines[index].ShouldStartWith(Keys[index]);
            }

            DryRunReceipt.TryParse(text).ShouldNotBeNull();
            ReceiptHoldsNoSecret(text);

        }
    }

    [Fact]
    public void TheReceiptCheckIgnoresHashesAndTimesButStillCatchesAWholeAmount()
    {
        var hash = "17001700" + new string('f', 56);
        var receipt = $"passed-at-utc=2026-12-17T06:26:06.1700000+00:00\nbackup-sha256={hash}\ntarget=2026-12-17T06:26:06.5525000+00:00\nplan-hash={hash}\nstaff-fingerprint={hash}\n";

        ReceiptHoldsNoSecret(receipt);

        Should.Throw<ShouldAssertException>(() => ReceiptHoldsNoSecret(receipt + "amount=1700\n"));
        Should.Throw<ShouldAssertException>(() => ReceiptHoldsNoSecret(receipt + "amount=1700.50\n"));
        Should.Throw<ShouldAssertException>(() => ReceiptHoldsNoSecret(receipt + "amount=55.25\n"));
        Should.Throw<ShouldAssertException>(() => ReceiptHoldsNoSecret(receipt + "name=Sample\n"));
    }

    [Theory]
    [InlineData("250,800", "250", true)]
    [InlineData("250,800", "800", true)]
    [InlineData("(2,550.00)", "550", true)]
    [InlineData("1,600.00", "1600", true)]
    [InlineData("12,450.00", "450", true)]
    [InlineData("1,601.00", "1600", false)]
    [InlineData("target=x|CSPS_Test_1a2b3c4d-0000-a200-b800-000000000450|y", "200", false)]
    [InlineData("target=x|CSPS_Test_1a2b3c4d-0120-1200-9800-000000000450|y", "800", false)]
    public void AnAmountIsSeenInAListAndNotInADatabaseName(string text, string amount, bool seen) =>
        FakeAmounts.HoldsWholeNumber(FakeAmounts.WithoutHashes(text), amount).ShouldBe(seen);

    [Fact]
    public void EveryAmountTheHarnessWritesIsCaughtAsAWholeNumberAndIgnoredInsideAHashOrATime()
    {
        FakeAmounts.All.ShouldBe(["1700", "1600", "550", "250", "55.25", "800", "450", "120", "125.5", "200"]);
        foreach (var amount in FakeAmounts.All)
        {
            var digits = amount.Replace(".", string.Empty, StringComparison.Ordinal);
            var hash = digits + new string('f', 64 - digits.Length);
            var time = digits.PadRight(7, '0');
            var receipt = $"passed-at-utc=2026-12-17T06:26:06.{time}+00:00\nbackup-sha256={hash}\ntarget=2026-12-17T06:26:06.{time}+00:00\nplan-hash={hash}\nstaff-fingerprint={hash}\n";

            ReceiptHoldsNoSecret(receipt);

            Should.Throw<ShouldAssertException>(() => ReceiptHoldsNoSecret(receipt + $"amount={amount}\n"), $"the amount {amount} as a number of its own");
            var money = ReportFormat.Money(decimal.Parse(amount, CultureInfo.InvariantCulture));
            Should.Throw<ShouldAssertException>(() => ReceiptHoldsNoSecret(receipt + $"amount={money}\n"), $"the amount {amount} in the money format the tool prints");
        }
    }

    [Fact]
    public async Task EveryRefusalLineHoldsNoConnectionTextHashOrPath()
    {
        var harness = await ToolHarness.CreateAsync();
        await using (harness)
        {
            var refusals = new List<ToolRun>();
            refusals.Add(await harness.RunOnWritableRestoreAsync("import"));
            refusals.Add(await harness.RunAsync("import"));
            await harness.ReceiptShowsRowsAsync("dbo.Orders", 9);
            refusals.Add(await harness.RunAsync("dry-run"));
            await harness.CorruptBackupAsync();
            refusals.Add(await harness.RunAsync("dry-run"));

            foreach (var run in refusals)
            {
                run.ExitCode.ShouldBe(Program.Refused);
                run.Error.Trim().ShouldBeOneOf(RunGuard.NotReadOnly, RunGuard.NoFreshDryRun, RunGuard.RestoreDiffers, RunGuard.NotVerified);
                foreach (var secret in new[] { "SENTINEL", "Data Source", "Server=", "CSPS_", harness.RestoreDatabaseName, harness.TargetDatabaseName, harness.BackupPath, Path.GetDirectoryName(harness.BackupPath)! })
                {
                    run.Error.ShouldNotContain(secret, Case.Insensitive);
                    run.Output.ShouldNotContain(secret, Case.Insensitive);
                }
            }
        }
    }

    [Fact]
    public void TheReceiptFormatReadsBackAndRefusesAnyOtherShape()
    {
        var receipt = new DryRunReceipt(new DateTimeOffset(2026, 12, 16, 10, 0, 0, TimeSpan.Zero), new string('a', 64), "server|database", new string('b', 64), new string('c', 64));

        DryRunReceipt.TryParse(receipt.Format()).ShouldBe(receipt);
        DryRunReceipt.TryParse(receipt.Format().Replace("\n", "\r\n", StringComparison.Ordinal)).ShouldBe(receipt);
        var lines = receipt.Format().Split('\n', StringSplitOptions.RemoveEmptyEntries);
        DryRunReceipt.TryParse(string.Join('\n', lines.Take(4)) + "\n").ShouldBeNull();
        DryRunReceipt.TryParse(string.Join('\n', lines) + "\nextra=1\n").ShouldBeNull();
        DryRunReceipt.TryParse(string.Join('\n', lines.Reverse()) + "\n").ShouldBeNull();
        DryRunReceipt.TryParse(receipt.Format().Replace(new string('b', 64), new string('B', 64), StringComparison.Ordinal)).ShouldBeNull();
        DryRunReceipt.TryParse(receipt.Format().Replace("+00:00", "+02:00", StringComparison.Ordinal)).ShouldBeNull();
        DryRunReceipt.TryParse(receipt.Format().Replace("target=server|database", "target=", StringComparison.Ordinal)).ShouldBeNull();
        DryRunReceipt.TryParse(string.Empty).ShouldBeNull();
    }

    [Fact]
    public void TheWindowIsSixtyMinutesAndNotTheFuture()
    {
        var passed = new DateTimeOffset(2026, 12, 16, 10, 0, 0, TimeSpan.Zero);
        var receipt = new DryRunReceipt(passed, new string('a', 64), "s|d", new string('b', 64), new string('c', 64));

        receipt.IsFreshAt(passed).ShouldBeTrue();
        receipt.IsFreshAt(passed.AddMinutes(60)).ShouldBeTrue();
        receipt.IsFreshAt(passed.AddMinutes(60).AddTicks(1)).ShouldBeFalse();
        receipt.IsFreshAt(passed.AddTicks(-1)).ShouldBeFalse();
    }

    private static void AssertRefused(ToolRun run, string line)
    {
        run.ExitCode.ShouldBe(Program.Refused, run.Error);
        run.Error.Trim().ShouldBe(line);
    }

    private static async Task<int> OrderCountAsync(ToolHarness harness)
    {
        var context = harness.Target.CreateContext();
        await using (context.ConfigureAwait(false))
        {
            return await context.Orders.AsNoTracking().IgnoreQueryFilters().CountAsync(TestContext.Current.CancellationToken);
        }
    }

    private static ConfirmedPair Matched(int number) => new($"Legacy staff {number}", true, PeopleMatchedBy.UserName, PeopleRoleCheck.Passes, false, Roles.Admin);

    private static ConfirmedPair Unmatched(int number) => new($"Legacy staff {number}", false, PeopleMatchedBy.None, PeopleRoleCheck.NotApplicable, false, null);

    private static async Task RenameAccountAsync(ToolHarness harness, string email, string newEmail)
    {
        var context = harness.Target.CreateContext();
        await using (context.ConfigureAwait(false))
        {
            var token = TestContext.Current.CancellationToken;
            var user = await context.Users.SingleAsync(candidate => candidate.Email == email, token);
            user.Email = newEmail;
            user.NormalizedEmail = newEmail.ToUpperInvariant();
            user.UserName = newEmail;
            user.NormalizedUserName = newEmail.ToUpperInvariant();
            await context.SaveChangesAsync(token);
        }
    }

    private static async Task AddAdminAsync(ToolHarness harness, string email)
    {
        var context = harness.Target.CreateContext();
        await using (context.ConfigureAwait(false))
        {
            var token = TestContext.Current.CancellationToken;
            var roleId = await context.Roles.Where(static role => role.Name == Roles.Admin).Select(static role => role.Id).SingleAsync(token);
            var id = Guid.NewGuid();
            context.Users.Add(new ApplicationUser
            {
                Id = id,
                FirstName = "Zed",
                LastName = "Zero",
                UserName = email,
                NormalizedUserName = email.ToUpperInvariant(),
                Email = email,
                NormalizedEmail = email.ToUpperInvariant(),
                EmailConfirmed = true,
                PasswordHash = "AAAA",
                SecurityStamp = Guid.NewGuid().ToString("N"),
                IsActive = true,
                CreatedAtUtc = TimeProvider.System.GetUtcNow(),
            });
            context.UserRoles.Add(new IdentityUserRole<Guid> { UserId = id, RoleId = roleId });
            await context.SaveChangesAsync(token);
        }
    }
}

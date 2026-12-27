using Csps.Application.Ports;
using Csps.Application.Security;
using Csps.Domain.Identity;
using Csps.Legacy.Shared.People;
using Csps.Legacy.Shared.Source;
using Csps.LegacyMigration.Guards;
using Csps.LegacyMigration.Hosting;
using Csps.LegacyMigration.Rehearsal;
using Csps.Testing;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Csps.LegacyMigration.Tests;

/// <summary>
/// 17 D-35: the rehearsal-admins verb adds the three Admins of the private file to the rehearsal database and to no other. A throwaway
/// CSPS_Test database stands in for the rehearsal one through the seams. Every person here is made up.
/// </summary>
public sealed class RehearsalAdminsTests
{
    private const string Verb = "rehearsal-admins";
    private const string Added = "Admins added: 3.";
    private const string Failed = "The Admins could not be added to the rehearsal database, so none was added. No details are printed, because they can hold names or emails. Check that no email in the Admins file is also the Manager's email, then start the rehearsal again.";
    private const string Stopped = "The command was stopped. Start the rehearsal again.";
    private const string TargetRefusal = "The database is not one the rehearsal may drop.";

    // A reserved address that never resolves, so a test aimed at it can never reach a real database.
    private const string UnreachableServer = "tcp:db.invalid.example,1433";

    [Fact]
    public async Task ItAddsThreeActiveAdminsWithoutAPasswordOrAnEmail()
    {
        using var file = new AdminsFile();
        await using var database = await CspsDatabase.CreateAsync();

        var run = await ToolHarness.RunWithSeamsAsync(SeamsFor(database, file), Verb);

        run.ExitCode.ShouldBe(Program.Succeeded, run.Error);
        run.Output.Trim().ShouldBe(Added);
        run.Error.ShouldBeEmpty();
        var context = database.CreateContext();
        await using (context.ConfigureAwait(false))
        {
            var token = TestContext.Current.CancellationToken;
            var users = await context.Users.AsNoTracking().Where(static user => user.Id != LegacyHolder.Id).OrderBy(static user => user.Email).ToListAsync(token);
            users.Select(static user => (user.Email ?? string.Empty, user.FirstName, user.LastName)).ShouldBe(AdminsFile.People);
            users.ShouldAllBe(static user => user.IsActive && user.PasswordHash == null && !user.EmailConfirmed && user.DeletedAtUtc == null && user.ManagerLockedAtUtc == null);

            var ids = users.ConvertAll(static user => user.Id);
            var roles = await (from link in context.UserRoles
                               join role in context.Roles on link.RoleId equals role.Id
                               where ids.Contains(link.UserId)
                               select role.Name).ToListAsync(token);
            roles.ShouldBe([Roles.Admin, Roles.Admin, Roles.Admin]);

            (await context.EmailOutbox.CountAsync(token)).ShouldBe(0, "No email is queued.");
            (await context.AccountTokens.CountAsync(token)).ShouldBe(0, "No invitation is made.");
        }
    }

    [Fact]
    public async Task ThePeopleCheckFindsTheThreeByTheirEmail()
    {
        using var file = new AdminsFile();
        await using var database = await CspsDatabase.CreateAsync();
        (await ToolHarness.RunWithSeamsAsync(SeamsFor(database, file), Verb)).ExitCode.ShouldBe(Program.Succeeded);

        var staff = await ReadStaffAsync(database);
        var people = LegacyPeople.Build(
            [.. AdminsFile.People.Select(static (person, index) => new FullAspNetUsersRow { Id = $"U{index}", UserName = $"old-user-{index}", Email = person.Email.ToUpperInvariant(), FirstName = "Old", LastName = $"Name{index}" })],
            [new FullAspNetRolesRow { Id = "R", Name = "Admin" }],
            [.. AdminsFile.People.Select(static (_, index) => new FullAspNetUserRolesRow { UserId = $"U{index}", RoleId = "R" })],
            staff);

        people.Pairs.Count.ShouldBe(3);
        people.Pairs.ShouldAllBe(static pair => pair.MatchedBy == PeopleMatchedBy.Email && pair.RoleCheck == PeopleRoleCheck.Passes && !pair.Ambiguous);
        people.Pairs.Select(static pair => pair.MatchedStaffId).ShouldBe(staff.Select(static person => (Guid?)person.Id), ignoreOrder: true);
    }

    [Fact]
    public void TheVerbTakesOnlyTheDryRunOptionAndSaysItWrites()
    {
        Program.Verbs.ContainsKey(Verb).ShouldBeTrue();
        Program.Verbs[Verb].AllowedOptions.ShouldBe([Program.DryRunOption]);
        Program.Verbs[Verb].WritesWithoutDryRun.ShouldBeTrue();
    }

    [Theory]
    [InlineData("--live")]
    [InlineData("--dry-run", "--live")]
    [InlineData("--dry-run", "--dry-run")]
    [InlineData("--stop-after-orders", "1")]
    [InlineData("CSPS_Rehearsal")]
    [InlineData("example-live-database")]
    [InlineData("Server=db.example.test;Database=example-live-database")]
    [InlineData("C:/example/rehearsal-admins.txt")]
    [InlineData("--file", "C:/example/rehearsal-admins.txt")]
    public async Task AnyOtherWordIsAUsageErrorAndThePromptIsNeverReached(params string[] words)
    {
        using var file = new AdminsFile();
        await using var database = await CspsDatabase.CreateAsync();
        var prompts = 0;
        var seams = SeamsFor(database, file) with
        {
            PromptForConnection = () =>
            {
                prompts++;
                return database.ConnectionString;
            },
            ReadConfirmation = () =>
            {
                prompts++;
                return database.DatabaseName;
            },
        };

        var run = await ToolHarness.RunWithSeamsAsync(seams, [Verb, .. words]);

        run.ExitCode.ShouldBe(Program.UsageError);
        run.Error.ShouldStartWith("Usage:");
        run.Error.ShouldContain(Verb);
        run.Output.ShouldBeEmpty();
        prompts.ShouldBe(0);
        (await AccountsAsync(database)).ShouldBe(0);
    }

    public static TheoryData<string, string> WrongTargets() => new()
    {
        { "denied CSPS_Dev", TargetGuard.NotRehearsal },
        { "denied CSPS_E2E", TargetGuard.NotRehearsal },
        { "denied CSPS_Legacy_Restore", TargetGuard.NotRehearsal },
        { "denied BetsLLC_Example", TargetGuard.NotRehearsal },
        { "another name", TargetGuard.NotRehearsal },
        { "no name", TargetGuard.NotRehearsal },
        { "another server", TargetGuard.NeedsLive },
        { "an attached file", TargetGuard.AttachFileNotAllowed },
        { "a failover partner", TargetGuard.FailoverPartnerNotAllowed },
    };

    [Theory]
    [MemberData(nameof(WrongTargets))]
    public async Task AWrongTargetIsRefusedOnBothLevelsBeforeAnyConnection(string target, string sentence)
    {
        using var file = new AdminsFile();
        var seams = WrongSeams(target, file);

        var run = await ToolHarness.RunWithSeamsAsync(seams, Verb);

        run.ExitCode.ShouldBe(Program.Refused);
        run.Error.Trim().ShouldBe(sentence);
        run.Output.ShouldBeEmpty();

        // Past the guard of Program, the verb checks the target again.
        var direct = await RunVerbDirectAsync(seams);
        direct.ExitCode.ShouldBe(Program.Failed);
        direct.Error.Trim().ShouldBe(Failed);
        direct.Output.ShouldBeEmpty();

        // The fixed text of the check, not a connection failure: nothing was opened.
        var refusal = await Should.ThrowAsync<InvalidOperationException>(() => RehearsalAdmins.AddAsync(seams, [], TestContext.Current.CancellationToken));
        refusal.Message.ShouldBe(TargetRefusal);
        refusal.InnerException.ShouldBeNull();
    }

    [Fact]
    public async Task ADatabaseThatCouldBeReachedButIsNotTheAllowedOneGetsNoAccount()
    {
        using var file = new AdminsFile();
        await using var database = await CspsDatabase.CreateAsync();
        var seams = SeamsFor(database, file) with { AllowedLocalTarget = MigrationSeams.RehearsalDatabaseName };

        (await ToolHarness.RunWithSeamsAsync(seams, Verb)).ExitCode.ShouldBe(Program.Refused);
        (await RunVerbDirectAsync(seams)).ExitCode.ShouldBe(Program.Failed);

        (await AccountsAsync(database)).ShouldBe(0);
    }

    [Fact]
    public void OnTheOwnerPcTheTargetAndTheFileAreFixed()
    {
        var seams = MigrationSeams.ForOwnerPc();
        var target = new SqlConnectionStringBuilder(seams.LocalTargetConnection);

        target.InitialCatalog.ShouldBe("CSPS_Rehearsal");
        target.DataSource.ShouldBe(@"(localdb)\MSSQLLocalDB");
        seams.AllowedLocalTarget.ShouldBe("CSPS_Rehearsal");
        seams.LocalDataSource.ShouldBe(@"(localdb)\MSSQLLocalDB");
        seams.RehearsalAdminsPath.Replace('\\', '/').ShouldEndWith("/_local/legacy-migration/rehearsal-admins.txt");
        seams.RehearsalManagerPath.Replace('\\', '/').ShouldEndWith("/_local/legacy-migration/rehearsal-manager.txt");
    }

    [Fact]
    public async Task ASecondRunAddsNothing()
    {
        using var file = new AdminsFile();
        await using var database = await CspsDatabase.CreateAsync();
        var seams = SeamsFor(database, file);
        (await ToolHarness.RunWithSeamsAsync(seams, Verb)).ExitCode.ShouldBe(Program.Succeeded);

        var again = await ToolHarness.RunWithSeamsAsync(seams, Verb);

        again.ExitCode.ShouldBe(Program.Failed);
        again.Error.Trim().ShouldBe(Failed);
        again.Output.ShouldBeEmpty();
        (await AccountsAsync(database)).ShouldBe(3);
    }

    [Fact]
    public async Task AnEmailThatIsInUseInOtherLetterCaseStopsAllThree()
    {
        using var file = new AdminsFile();
        await using var database = await CspsDatabase.CreateAsync();
        await AddManagerAsync(database, AdminsFile.People[2].Email.ToUpperInvariant());

        var run = await ToolHarness.RunWithSeamsAsync(SeamsFor(database, file), Verb);

        run.ExitCode.ShouldBe(Program.Failed);
        run.Error.Trim().ShouldBe(Failed);
        run.Output.ShouldBeEmpty();
        (await AccountsAsync(database)).ShouldBe(1, "Only the account that was there before is left: the first two were rolled back.");
    }

    [Fact]
    public async Task ADatabaseWithoutTablesFailsWithTheSameSentence()
    {
        using var file = new AdminsFile();
        await using var database = await CspsDatabase.CreateEmptyAsync(170);

        var run = await ToolHarness.RunWithSeamsAsync(SeamsFor(database, file), Verb);

        run.ExitCode.ShouldBe(Program.Failed);
        run.Error.Trim().ShouldBe(Failed);
        run.Output.ShouldBeEmpty();
    }

    [Fact]
    public async Task ACancelPrintsTheStopSentenceOnlyAndAddsNothing()
    {
        using var file = new AdminsFile();
        await using var database = await CspsDatabase.CreateAsync();
        using var cancel = new CancellationTokenSource();
        await cancel.CancelAsync();
        using var output = new StringWriter();
        using var error = new StringWriter();

        var exit = await Program.RunAsync([Verb], SeamsFor(database, file), output, error, cancel.Token);

        exit.ShouldBe(Program.Failed);
        error.ToString().Trim().ShouldBe(Stopped);
        output.ToString().ShouldBeEmpty();
        (await AccountsAsync(database)).ShouldBe(0);
    }

    [Fact]
    public async Task ADryRunOnlyChecksTheFileAndConnectsToNothing()
    {
        using var file = new AdminsFile();

        var run = await ToolHarness.RunWithSeamsAsync(UnreachableSeams("CSPS_Rehearsal", file), Verb, Program.DryRunOption);

        run.ExitCode.ShouldBe(Program.Succeeded, run.Error);
        run.Output.Trim().ShouldBe("Admins file: 3 people, ready.");
        run.Error.ShouldBeEmpty();
    }

    [Fact]
    public void OnlyThisCommandOfTheToolCanMakeAccounts()
    {
        var tool = Path.Combine(RunFiles.RepositoryRoot(), "tools", "Csps.LegacyMigration");
        var separator = Path.DirectorySeparatorChar;

        var makers = Directory.EnumerateFiles(tool, "*.cs", SearchOption.AllDirectories)
            .Where(file => !file.Contains($"{separator}obj{separator}", StringComparison.Ordinal) && !file.Contains($"{separator}bin{separator}", StringComparison.Ordinal))
            .Where(static file => File.ReadAllText(file) is var text && (text.Contains("AddCspsIdentity", StringComparison.Ordinal) || text.Contains("IUserAccounts", StringComparison.Ordinal) || text.Contains("UserManager", StringComparison.Ordinal)))
            .Select(Path.GetFileName);

        makers.ShouldBe(["RehearsalAdmins.cs"]);
    }

    private static async Task<ToolRun> RunVerbDirectAsync(MigrationSeams seams)
    {
        using var output = new StringWriter();
        using var error = new StringWriter();
        var exit = await Program.RehearsalAdminsAsync(seams, dryRun: false, output, error, TestContext.Current.CancellationToken);
        return new ToolRun(exit, output.ToString(), error.ToString());
    }

    private static MigrationSeams WrongSeams(string target, AdminsFile file)
    {
        const string Allowed = "CSPS_Rehearsal";
        var name = TestDatabaseName.NewName();
        return target switch
        {
            "another name" => UnreachableSeams(name, file) with { AllowedLocalTarget = Allowed },
            "no name" => UnreachableSeams(string.Empty, file) with { AllowedLocalTarget = Allowed },
            "another server" => UnreachableSeams(Allowed, file) with { LocalDataSource = "tcp:other.invalid.example,1433" },
            "an attached file" => With("AttachDBFilename", "example-database.mdf"),
            "a failover partner" => With("Failover Partner", "partner.invalid.example"),
            _ => UnreachableSeams(target.Split(' ')[1], file),
        };

        MigrationSeams With(string key, string value)
        {
            var seams = UnreachableSeams(name, file);
            return seams with { LocalTargetConnection = new SqlConnectionStringBuilder(seams.LocalTargetConnection) { [key] = value }.ConnectionString };
        }
    }

    // Seams that treat a throwaway database as the rehearsal one.
    private static MigrationSeams SeamsFor(CspsDatabase database, AdminsFile file) =>
        SeamsAt(database.ConnectionString, file) with { AllowedLocalTarget = database.DatabaseName };

    private static MigrationSeams UnreachableSeams(string name, AdminsFile file) =>
        SeamsAt(new SqlConnectionStringBuilder { DataSource = UnreachableServer, InitialCatalog = name, IntegratedSecurity = true, ConnectTimeout = 1 }.ConnectionString, file) with { AllowedLocalTarget = name };

    private static MigrationSeams SeamsAt(string target, AdminsFile file) =>
        new($"Data Source={UnreachableServer};Initial Catalog=dummy-source", target, TimeProvider.System, new RunFiles("dummy.bak", "dummy-receipt.md", "0000000000000000", "dummy-dry-run.txt"))
        {
            LocalDataSource = new SqlConnectionStringBuilder(target).DataSource,
            RehearsalAdminsPath = file.FilePath,
        };

    private static async Task<IReadOnlyList<LiveStaff>> ReadStaffAsync(CspsDatabase database)
    {
        var provider = MigrationHost.Build(database.ConnectionString, TimeProvider.System, "test", dryRun: true);
        await using (provider.ConfigureAwait(false))
        {
            await using var scope = provider.CreateAsyncScope();
            var context = database.CreateContext();
            await using (context.ConfigureAwait(false))
            {
                return await StaffReader.ReadStaffAsync(scope.ServiceProvider.GetRequiredService<IStaffMoneyReader>(), context, TestContext.Current.CancellationToken);
            }
        }
    }

    private static async Task<int> AccountsAsync(CspsDatabase database)
    {
        var context = database.CreateContext();
        await using (context.ConfigureAwait(false))
        {
            return await context.Users.IgnoreQueryFilters().CountAsync(static user => user.Id != LegacyHolder.Id, TestContext.Current.CancellationToken);
        }
    }

    private static async Task AddManagerAsync(CspsDatabase database, string email)
    {
        var context = database.CreateContext();
        await using (context.ConfigureAwait(false))
        {
            context.Users.Add(new Csps.Infrastructure.Identity.ApplicationUser
            {
                Id = Guid.NewGuid(),
                FirstName = "Zed",
                LastName = "Zero",
                UserName = email,
                NormalizedUserName = email.ToUpperInvariant(),
                Email = email,
                NormalizedEmail = email.ToUpperInvariant(),
                SecurityStamp = Guid.NewGuid().ToString("N"),
                CreatedAtUtc = TimeProvider.System.GetUtcNow(),
            });
            await context.SaveChangesAsync(TestContext.Current.CancellationToken);
        }
    }
}

/// <summary>A made-up Admins file in its own temporary folder.</summary>
internal sealed class AdminsFile : IDisposable
{
    private readonly DirectoryInfo _folder = Directory.CreateTempSubdirectory("csps-admins-");

    /// <summary>Writes the file with three good people, or with the given text.</summary>
    /// <param name="text">The text of the file.</param>
    public AdminsFile(string? text = null) => File.WriteAllText(FilePath, text ?? Good);

    /// <summary>Gets the three made-up people of the good file, in email order.</summary>
    public static IReadOnlyList<(string Email, string FirstName, string LastName)> People { get; } =
    [
        ("quill-1@example.invalid", "Quilla", "Onesample"),
        ("quill-2@example.invalid", "Quentin", "Twosample"),
        ("quill-3@example.invalid", "Qadira Mae", "Threesample"),
    ];

    /// <summary>Gets the text of a good file.</summary>
    public static string Good { get; } = string.Join('\n', People.Select(static person => $"email={person.Email}\nfirst-name={person.FirstName}\nlast-name={person.LastName}"));

    /// <summary>Gets where the file is.</summary>
    public string FilePath => Path.Combine(_folder.FullName, "admins.txt");

    /// <inheritdoc />
    public void Dispose() => _folder.Delete(recursive: true);
}

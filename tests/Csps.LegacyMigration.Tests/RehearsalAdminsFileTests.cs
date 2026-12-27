using System.Text;
using Csps.LegacyMigration.Guards;
using Csps.LegacyMigration.Hosting;
using Csps.LegacyMigration.Rehearsal;
using Csps.Testing;
using Microsoft.Data.SqlClient;

namespace Csps.LegacyMigration.Tests;

/// <summary>
/// 17 D-35: a wrong Admins file is refused with a fixed sentence that names at most the key and the person's place. No text of the file
/// ever reaches the output. Every person here is made up.
/// </summary>
public sealed class RehearsalAdminsFileTests
{
    private const string Verb = "rehearsal-admins";
    private const string Ready = "Admins file: 3 people, ready.";
    private const string NotFound = "The Admins file was not found: _local/legacy-migration/rehearsal-admins.txt. Create it with the keys email, first-name and last-name for each of the 3 people.";
    private const string Unreadable = "The Admins file could not be read. Save it as UTF-8 text and close it in other programs.";
    private const string WrongCount = "The Admins file must hold exactly 3 people.";
    private const string NoEquals = "The Admins file has a line that is not in the form key=value.";
    private const string UnknownKey = "The Admins file has a key that is not email, first-name or last-name.";
    private const string EmailFirst = "The Admins file must start each person with the key: email.";
    private const string SameEmail = "The Admins file has the same email for two people.";

    // A reserved address that never resolves: a dry run that tried to connect would fail.
    private const string UnreachableServer = "tcp:db.invalid.example,1433";

    private const string One = "email=quill-1@example.invalid\nfirst-name=Quilla\nlast-name=Onesample\n";
    private const string Two = "email=quill-2@example.invalid\nfirst-name=Quentin\nlast-name=Twosample\n";
    private const string Three = "email=quill-3@example.invalid\nfirst-name=Qadira\nlast-name=Threesample\n";

    private static readonly string LongName = new('Q', 101);

    /// <summary>The wrong files: a label, the text and the sentence.</summary>
    /// <returns>The rows.</returns>
    public static TheoryData<string, string, string> WrongFiles() => new()
    {
        { "empty", "", WrongCount },
        { "only a comment", "# Quillcomment\n", WrongCount },
        { "two people", One + Two, WrongCount },
        { "four people", One + Two + Three + "email=quill-4@example.invalid\nfirst-name=Quade\nlast-name=Foursample\n", WrongCount },
        { "four people, the last not complete", One + Two + Three + "email=quill-4@example.invalid\n", WrongCount },
        { "no first name", One + "email=quill-2@example.invalid\nlast-name=Twosample\n" + Three, NoValue("first-name", 2) },
        { "no last name", One + Two + "email=quill-3@example.invalid\nfirst-name=Qadira\n", NoValue("last-name", 3) },
        { "empty email", "email=\nfirst-name=Quilla\nlast-name=Onesample\n" + Two + Three, NoValue("email", 1) },
        { "empty first name", One + "email=quill-2@example.invalid\nfirst-name=   \nlast-name=Twosample\n" + Three, NoValue("first-name", 2) },
        { "empty last name", One + Two + "email=quill-3@example.invalid\nfirst-name=Qadira\nlast-name=\n", NoValue("last-name", 3) },
        { "first name twice", One + Two + "email=quill-3@example.invalid\nfirst-name=Qadira\nfirst-name=Quillextra\nlast-name=Threesample\n", Twice("first-name", 3) },
        { "last name twice", One + "last-name=Quillextra\n" + Two + Three, Twice("last-name", 1) },
        { "email twice", "email=quill-1@example.invalid\n" + One + Two + Three, Twice("email", 1) },
        { "unknown key", One + "Quillkey=Quillvalue\n" + Two + Three, UnknownKey },
        { "a role key", One + "role=Manager\n" + Two + Three, UnknownKey },
        { "a password key", One + "password=not-a-real-password\n" + Two + Three, UnknownKey },
        { "a line without an equals sign", One + "Quillstray\n" + Two + Three, NoEquals },
        { "a line without a key", One + "=Quillstray\n" + Two + Three, NoEquals },
        { "a name before the email", "first-name=Quilla\nemail=quill-1@example.invalid\nlast-name=Onesample\n" + Two + Three, EmailFirst },
        { "email without an at sign", One + Two + Three.Replace("@", ".", StringComparison.Ordinal), NotAnEmail(3) },
        { "email with two at signs", One.Replace("@", "@@", StringComparison.Ordinal) + Two + Three, NotAnEmail(1) },
        { "email that is too long", One + "email=" + new string('q', 250) + "@example.invalid\nfirst-name=Quentin\nlast-name=Twosample\n" + Three, NotAnEmail(2) },
        { "email with a comma at the end", One + Two.Replace("invalid", "invalid,", StringComparison.Ordinal) + Three, NotAnEmail(2) },
        { "email in quotes", One.Replace("quill-1@example.invalid", "\"quill-1@example.invalid\"", StringComparison.Ordinal) + Two + Three, NotAnEmail(1) },
        { "email with a space", One.Replace("quill-1", "quill 1", StringComparison.Ordinal) + Two + Three, NotAnEmail(1) },
        { "email without a dot", One.Replace("example.invalid", "example-invalid", StringComparison.Ordinal) + Two + Three, NotAnEmail(1) },
        { "long first name", One.Replace("Quilla", LongName, StringComparison.Ordinal) + Two + Three, TooLong("first-name", 1) },
        { "long last name", One + Two + Three.Replace("Threesample", LongName, StringComparison.Ordinal), TooLong("last-name", 3) },
        { "first name with a comma at the end", One + Two.Replace("Quentin", "Quentin,", StringComparison.Ordinal) + Three, Punctuation("first-name", 2) },
        { "last name with a quote at the end", One + Two + Three.Replace("Threesample", "Threesample\"", StringComparison.Ordinal), Punctuation("last-name", 3) },
        { "last name with a curly quote at the end", One.Replace("Onesample", "Onesample\u201D", StringComparison.Ordinal) + Two + Three, Punctuation("last-name", 1) },
        { "email still a placeholder", One.Replace("quill-1@example.invalid", "<quill email>", StringComparison.Ordinal) + Two + Three, AngleBracket("email", 1) },
        { "first name still a placeholder", One + Two.Replace("Quentin", "<quill given name>", StringComparison.Ordinal) + Three, AngleBracket("first-name", 2) },
        { "last name still a placeholder", One + Two + Three.Replace("Threesample", "<quill family name>", StringComparison.Ordinal), AngleBracket("last-name", 3) },
        { "first name with only the opening bracket", One.Replace("Quilla", "<Quilla", StringComparison.Ordinal) + Two + Three, AngleBracket("first-name", 1) },
        { "last name with only the closing bracket", One + Two.Replace("Twosample", "Two>sample", StringComparison.Ordinal) + Three, AngleBracket("last-name", 2) },
        { "same email twice", One + Two + Three.Replace("quill-3", "QUILL-1", StringComparison.Ordinal), SameEmail },
    };

    [Theory]
    [MemberData(nameof(WrongFiles))]
    public async Task AWrongFileIsRefusedWithItsOwnSentence(string label, string text, string sentence)
    {
        label.ShouldNotBeEmpty();
        using var file = new AdminsFile(text);

        foreach (var args in new string[][] { [Verb, Program.DryRunOption], [Verb] })
        {
            var run = await ToolHarness.RunWithSeamsAsync(UnreachableSeams(file.FilePath), args);

            run.ExitCode.ShouldBe(Program.Refused);
            run.Error.Trim().ShouldBe(sentence);
            run.Output.ShouldBeEmpty();
        }
    }

    // The Manager gets an account before the Admins do, so the same email would stop the rehearsal after the database was dropped.
    [Theory]
    [InlineData("email=quill-2@example.invalid\nfirst-name=Quillmanager\nlast-name=Foursample\n", 2)]
    [InlineData("# Quillcomment\nfirst-name=Quillmanager\n  EMAIL = QUILL-3@Example.Invalid  \nQuillstray\n", 3)]
    [InlineData("email=quill-9@example.invalid\nemail=quill-1@example.invalid\n", 1)]
    public async Task AnAdminWithTheManagersEmailIsRefusedBeforeAnythingIsDropped(string managerText, int place)
    {
        using var file = new AdminsFile(One + Two + Three);
        using var manager = new AdminsFile(managerText);

        foreach (var args in new string[][] { [Verb, Program.DryRunOption], [Verb] })
        {
            var run = await ToolHarness.RunWithSeamsAsync(UnreachableSeams(file.FilePath) with { RehearsalManagerPath = manager.FilePath }, args);

            run.ExitCode.ShouldBe(Program.Refused);
            run.Error.Trim().ShouldBe($"The Admins file has the same email as the Manager file (person {place}).");
            run.Output.ShouldBeEmpty();
        }
    }

    // The script checks the Manager file itself, so the tool only compares an email it finds.
    [Theory]
    [InlineData("email=quill-9@example.invalid\nfirst-name=Quilla\nlast-name=Onesample\n")]
    [InlineData("#email=quill-1@example.invalid\nfirst-name=Quilla\n")]
    [InlineData("")]
    [InlineData(null)]
    public async Task AManagerFileWithAnotherEmailOrNoneIsNoProblem(string? managerText)
    {
        using var file = new AdminsFile(One + Two + Three);
        using var manager = new AdminsFile(managerText ?? string.Empty);
        if (managerText is null)
        {
            File.Delete(manager.FilePath);
        }

        var run = await ToolHarness.RunWithSeamsAsync(UnreachableSeams(file.FilePath) with { RehearsalManagerPath = manager.FilePath }, Verb, Program.DryRunOption);

        run.ExitCode.ShouldBe(Program.Succeeded, run.Error);
        run.Output.Trim().ShouldBe(Ready);
    }

    [Theory]
    [InlineData(One + Two + Three)]
    [InlineData("# The three people\n\n" + One + "\n   \n# second\n  " + Two + "\n" + Three + "\n\n")]
    [InlineData("  email = quill-1@example.invalid  \n first-name\t=  Quilla \nlast-name =Onesample\n" + Two + Three)]
    [InlineData("EMAIL=quill-1@example.invalid\nLast-Name=Onesample\nFirst-Name=Quilla\n" + Two + Three)]
    public async Task AGoodFileGivesTheThreePeople(string text)
    {
        using var file = new AdminsFile(text);

        var read = await RehearsalAdminsFile.ReadAsync(file.FilePath, TestContext.Current.CancellationToken);

        read.Refusal.ShouldBeNull();
        read.People.Select(static person => (person.Email, person.FirstName, person.LastName)).ShouldBe(
        [
            ("quill-1@example.invalid", "Quilla", "Onesample"),
            ("quill-2@example.invalid", "Quentin", "Twosample"),
            ("quill-3@example.invalid", "Qadira", "Threesample"),
        ]);

        var run = await ToolHarness.RunWithSeamsAsync(UnreachableSeams(file.FilePath), Verb, Program.DryRunOption);
        run.ExitCode.ShouldBe(Program.Succeeded, run.Error);
        run.Output.Trim().ShouldBe(Ready);
        run.Error.ShouldBeEmpty();
    }

    [Fact]
    public async Task ANameKeepsItsAccentsItsApostropheAndAnEqualsSignInside()
    {
        using var file = new AdminsFile(One.Replace("Quilla", "Quill\u00F1a", StringComparison.Ordinal) + Two.Replace("Twosample", "O'Two Jr.", StringComparison.Ordinal) + Three.Replace("Qadira", "Qa=dira", StringComparison.Ordinal));

        var read = await RehearsalAdminsFile.ReadAsync(file.FilePath, TestContext.Current.CancellationToken);

        read.Refusal.ShouldBeNull();
        read.People[0].FirstName.ShouldBe("Quill\u00F1a");
        read.People[1].LastName.ShouldBe("O'Two Jr.");
        read.People[2].FirstName.ShouldBe("Qa=dira");
    }

    [Fact]
    public async Task AMissingFileIsNamedByItsFixedPlaceOnly()
    {
        using var file = new AdminsFile();
        var missing = Path.Combine(Path.GetDirectoryName(file.FilePath)!, "quill-missing.txt");

        foreach (var args in new string[][] { [Verb, Program.DryRunOption], [Verb] })
        {
            var run = await ToolHarness.RunWithSeamsAsync(UnreachableSeams(missing), args);

            run.ExitCode.ShouldBe(Program.Refused);
            run.Error.Trim().ShouldBe(NotFound);
            run.Output.ShouldBeEmpty();
        }
    }

    [Fact]
    public async Task AFileThatIsNotUtf8IsRefusedSoNoLetterIsLost()
    {
        using var file = new AdminsFile();
        await File.WriteAllBytesAsync(file.FilePath, Encoding.Latin1.GetBytes(One.Replace("Quilla", "Quill\u00F1a", StringComparison.Ordinal) + Two + Three), TestContext.Current.CancellationToken);

        var run = await ToolHarness.RunWithSeamsAsync(UnreachableSeams(file.FilePath), Verb, Program.DryRunOption);

        run.ExitCode.ShouldBe(Program.Refused);
        run.Error.Trim().ShouldBe(Unreadable);
        run.Output.ShouldBeEmpty();
    }

    [Fact]
    public async Task AFileThatAnotherProgramHoldsIsRefused()
    {
        Assert.SkipUnless(OperatingSystem.IsWindows(), "Only Windows locks a file against readers.");
        using var file = new AdminsFile();
        await using var held = new FileStream(file.FilePath, FileMode.Open, FileAccess.ReadWrite, FileShare.None);

        var run = await ToolHarness.RunWithSeamsAsync(UnreachableSeams(file.FilePath), Verb, Program.DryRunOption);

        run.ExitCode.ShouldBe(Program.Refused);
        run.Error.Trim().ShouldBe(Unreadable);
    }

    [Fact]
    public async Task NoWrongFileShowsAnyOfItsTextOrAddsAnAccount()
    {
        var shown = new StringBuilder();
        await using var database = await CspsDatabase.CreateAsync();
        foreach (var row in WrongFiles())
        {
            var (_, text, _) = row.Data;
            using var file = new AdminsFile(text);
            var seams = UnreachableSeams(file.FilePath) with
            {
                LocalTargetConnection = database.ConnectionString,
                LocalDataSource = new SqlConnectionStringBuilder(database.ConnectionString).DataSource,
                AllowedLocalTarget = database.DatabaseName,
            };
            var dry = await ToolHarness.RunWithSeamsAsync(seams, Verb, Program.DryRunOption);
            var real = await ToolHarness.RunWithSeamsAsync(seams, Verb);
            real.ExitCode.ShouldBe(Program.Refused);
            real.Error.ShouldBe(dry.Error);
            var output = dry.Output + dry.Error + real.Output + real.Error;
            shown.Append(output);

            foreach (var value in ValuesOf(text))
            {
                output.ShouldNotContain(value, Case.Insensitive);
            }
        }

        var all = shown.ToString();
        all.ShouldNotContain("quill", Case.Insensitive);
        all.ShouldNotContain("example", Case.Insensitive);
        all.ShouldNotContain("sample", Case.Insensitive);
        all.ShouldNotContain("@");
        all.ShouldNotContain(Path.GetTempPath());

        var context = database.CreateContext();
        await using (context.ConfigureAwait(false))
        {
            context.Users.Count(static user => user.Id != Csps.Domain.Identity.LegacyHolder.Id).ShouldBe(0);
        }
    }

    [Fact]
    public async Task ThePeopleAndTheResultPrintOnlyTheirTypeNames()
    {
        using var file = new AdminsFile();

        var read = await RehearsalAdminsFile.ReadAsync(file.FilePath, TestContext.Current.CancellationToken);

        $"{read}".ShouldBe(nameof(RehearsalAdminsFile));
        read.People.Select(static person => $"{person}").Distinct().ShouldBe([nameof(RehearsalPerson)]);
    }

    private static string NoValue(string key, int place) => $"The Admins file has no value for the key: {key} (person {place}).";

    private static string Twice(string key, int place) => $"The Admins file has a key twice: {key} (person {place}).";

    private static string NotAnEmail(int place) => $"The Admins file has an email that is not a plain address (person {place}).";

    private static string TooLong(string key, int place) => $"The Admins file has a value that is longer than 100 characters for the key: {key} (person {place}).";

    private static string Punctuation(string key, int place) => $"The Admins file has extra punctuation at the end of the key: {key} (person {place}).";

    private static string AngleBracket(string key, int place) => $"The Admins file still has an angle bracket in the key: {key} (person {place}).";

    // The values of the file and its stray words, without the short or empty ones.
    private static IEnumerable<string> ValuesOf(string text) =>
        text.Split('\n').Select(static line => line[(line.IndexOf('=', StringComparison.Ordinal) + 1)..].Trim()).Where(static value => value.Length > 3);

    private static MigrationSeams UnreachableSeams(string path)
    {
        const string Name = "CSPS_Rehearsal";
        var target = new SqlConnectionStringBuilder { DataSource = UnreachableServer, InitialCatalog = Name, IntegratedSecurity = true, ConnectTimeout = 1 }.ConnectionString;
        return new MigrationSeams($"Data Source={UnreachableServer};Initial Catalog=dummy-source", target, TimeProvider.System, new RunFiles("dummy.bak", "dummy-receipt.md", "0000000000000000", "dummy-dry-run.txt"))
        {
            LocalDataSource = UnreachableServer,
            RehearsalAdminsPath = path,
        };
    }
}

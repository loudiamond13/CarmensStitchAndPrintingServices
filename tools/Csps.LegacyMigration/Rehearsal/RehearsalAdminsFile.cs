using System.Text;
using System.Text.RegularExpressions;
using Csps.Application.Security;
using Csps.Application.Users;

namespace Csps.LegacyMigration.Rehearsal;

/// <summary>One person of the private Admins file.</summary>
/// <param name="Email">The email the person had in the old system.</param>
/// <param name="FirstName">The first name.</param>
/// <param name="LastName">The last name.</param>
internal sealed record RehearsalPerson(string Email, string FirstName, string LastName)
{
    /// <summary>Gives only the type name, so no email or name is ever printed.</summary>
    /// <returns>The type name.</returns>
    public override string ToString() => nameof(RehearsalPerson);
}

/// <summary>
/// What the private Admins file holds: the three people, or the sentence that refuses it. A refusal is a fixed sentence that names at most
/// the key and the person's place. It never holds text from the file.
/// </summary>
internal sealed partial record RehearsalAdminsFile
{
    /// <summary>How many people the file must hold (17 D-35).</summary>
    public const int PeopleCount = 3;

    private const string EmailKey = "email";
    private const string FirstNameKey = "first-name";
    private const string LastNameKey = "last-name";

    private const string NotFound = "The Admins file was not found: _local/legacy-migration/rehearsal-admins.txt. Create it with the keys email, first-name and last-name for each of the 3 people.";
    private const string Unreadable = "The Admins file could not be read. Save it as UTF-8 text and close it in other programs.";
    private const string WrongCount = "The Admins file must hold exactly 3 people.";
    private const string NoEquals = "The Admins file has a line that is not in the form key=value.";
    private const string UnknownKey = "The Admins file has a key that is not email, first-name or last-name.";
    private const string EmailFirst = "The Admins file must start each person with the key: email.";
    private const string SameEmail = "The Admins file has the same email for two people.";

    private static readonly string[] Keys = [EmailKey, FirstNameKey, LastNameKey];

    /// <summary>Gets the people; empty when the file is refused.</summary>
    public IReadOnlyList<RehearsalPerson> People { get; private init; } = [];

    /// <summary>Gets the sentence that refuses the file, or null.</summary>
    public string? Refusal { get; private init; }

    /// <summary>Reads and checks the file. Only the checked people leave this method.</summary>
    /// <param name="path">Where the file is.</param>
    /// <param name="cancellationToken">Cancels the read.</param>
    /// <returns>The people or the refusal.</returns>
    public static async Task<RehearsalAdminsFile> ReadAsync(string path, CancellationToken cancellationToken)
    {
        if (!File.Exists(path))
        {
            return Refuse(NotFound);
        }

        try
        {
            // A letter that is not UTF-8 is refused, so a name is never saved with a letter lost.
            var utf8 = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true);
            return Check(await File.ReadAllLinesAsync(path, utf8, cancellationToken).ConfigureAwait(false));
        }
        catch (Exception caught) when (caught is IOException or UnauthorizedAccessException or DecoderFallbackException)
        {
            return Refuse(Unreadable);
        }
    }

    /// <summary>
    /// Compares the people with the email of the Manager file, which is read as the rehearsal script reads it. A file that is missing, cannot be
    /// read or has no email is not a problem here: the script checks it.
    /// </summary>
    /// <param name="managerPath">Where the Manager file is.</param>
    /// <param name="cancellationToken">Cancels the read.</param>
    /// <returns>The refusal, or null when no person has the Manager's email.</returns>
    public async Task<string?> SameEmailAsManagerAsync(string managerPath, CancellationToken cancellationToken)
    {
        if (!File.Exists(managerPath))
        {
            return null;
        }

        string[] lines;
        try
        {
            lines = await File.ReadAllLinesAsync(managerPath, cancellationToken).ConfigureAwait(false);
        }
        catch (Exception caught) when (caught is IOException or UnauthorizedAccessException)
        {
            return null;
        }

        var email = lines.Select(static line => line.Trim())
            .Where(static line => !line.StartsWith('#'))
            .Select(static line => line.Split('=', 2, StringSplitOptions.TrimEntries))
            .LastOrDefault(static pair => pair.Length == 2 && pair[0].Equals(EmailKey, StringComparison.OrdinalIgnoreCase))?[1];
        var place = People.Select(static person => person.Email).ToList().FindIndex(known => known.Equals(email, StringComparison.OrdinalIgnoreCase)) + 1;
        return place > 0 ? $"The Admins file has the same email as the Manager file (person {place})." : null;
    }

    /// <summary>Gives only the type name, so no email or name is ever printed.</summary>
    /// <returns>The type name.</returns>
    public override string ToString() => nameof(RehearsalAdminsFile);

    // The form of the file first, then the values of each person, then the emails against each other.
    private static RehearsalAdminsFile Check(string[] lines)
    {
        var found = new List<Dictionary<string, string>>();
        foreach (var line in lines)
        {
            if (AddLine(line.Trim(), found) is { } refusal)
            {
                return Refuse(refusal);
            }
        }

        if (MissingKey(found) is { } missing)
        {
            return Refuse(missing);
        }

        if (found.Count != PeopleCount)
        {
            return Refuse(WrongCount);
        }

        var people = found.ConvertAll(static values => new RehearsalPerson(values[EmailKey], values[FirstNameKey], values[LastNameKey]));
        for (var index = 0; index < people.Count; index++)
        {
            if (WrongValue(people[index], index + 1) is { } wrong)
            {
                return Refuse(wrong);
            }
        }

        return people.DistinctBy(static person => person.Email, StringComparer.OrdinalIgnoreCase).Count() == PeopleCount
            ? new() { People = people }
            : Refuse(SameEmail);
    }

    // Puts one line with its person; the key email starts a new one. Gives the refusal, or null.
    private static string? AddLine(string line, List<Dictionary<string, string>> found)
    {
        if (line.Length == 0 || line.StartsWith('#'))
        {
            return null;
        }

        var split = line.IndexOf('=', StringComparison.Ordinal);
        if (split < 1)
        {
            return NoEquals;
        }

        var written = line[..split].Trim();
        if (Array.Find(Keys, known => known.Equals(written, StringComparison.OrdinalIgnoreCase)) is not { } key)
        {
            return UnknownKey;
        }

        if (key == EmailKey && (found.Count == 0 || found[^1].Count > 1))
        {
            if (MissingKey(found) is { } missing)
            {
                return missing;
            }

            if (found.Count == PeopleCount)
            {
                return WrongCount;
            }

            found.Add([]);
        }

        if (found.Count == 0)
        {
            return EmailFirst;
        }

        var value = line[(split + 1)..].Trim();
        return !found[^1].TryAdd(key, value) ? $"The Admins file has a key twice: {key} (person {found.Count})."
            : value.Length == 0 ? NoValue(key, found.Count)
            : null;
    }

    // The first key the last person does not have.
    private static string? MissingKey(List<Dictionary<string, string>> found) =>
        found.Count > 0 && Array.Find(Keys, key => !found[^1].ContainsKey(key)) is { } key ? NoValue(key, found.Count) : null;

    // The rules of the Users page, plus three the rehearsal script has for the Manager file: no angle bracket, a stricter email form and no punctuation after a name.
    private static string? WrongValue(RehearsalPerson person, int place)
    {
        if (Array.Find([(Key: EmailKey, Value: person.Email), (Key: FirstNameKey, Value: person.FirstName), (Key: LastNameKey, Value: person.LastName)], static pair => pair.Value.AsSpan().ContainsAny('<', '>')) is { Key: { } marked })
        {
            return $"The Admins file still has an angle bracket in the key: {marked} (person {place}).";
        }

        var result = new CreateUserRequestValidator().Validate(new CreateUserRequest(person.FirstName, person.LastName, person.Email, Roles.Admin, CreateUserRequest.InvitationAccess, TemporaryPassword: null));
        var wrong = result.Errors.Select(static failure => failure.PropertyName).ToHashSet(StringComparer.Ordinal);
        return wrong.Contains(nameof(CreateUserRequest.Email)) || !PlainAddress().IsMatch(person.Email) ? $"The Admins file has an email that is not a plain address (person {place})."
            : wrong.Contains(nameof(CreateUserRequest.FirstName)) ? TooLong(FirstNameKey, place)
            : wrong.Contains(nameof(CreateUserRequest.LastName)) ? TooLong(LastNameKey, place)
            : EndPunctuation().IsMatch(person.FirstName) ? Punctuation(FirstNameKey, place)
            : EndPunctuation().IsMatch(person.LastName) ? Punctuation(LastNameKey, place)
            : null;
    }

    private static string NoValue(string key, int place) => $"The Admins file has no value for the key: {key} (person {place}).";

    private static string TooLong(string key, int place) => $"The Admins file has a value that is longer than 100 characters for the key: {key} (person {place}).";

    private static string Punctuation(string key, int place) => $"The Admins file has extra punctuation at the end of the key: {key} (person {place}).";

    private static RehearsalAdminsFile Refuse(string sentence) => new() { Refusal = sentence };

    [GeneratedRegex("""^[^\s@,;:"<>()]+@[A-Za-z0-9-]+(\.[A-Za-z0-9-]+)+\z""", RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 1000)]
    private static partial Regex PlainAddress();

    [GeneratedRegex("""[,;:"'\u2018\u2019\u201C\u201D]\z""", RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 1000)]
    private static partial Regex EndPunctuation();
}

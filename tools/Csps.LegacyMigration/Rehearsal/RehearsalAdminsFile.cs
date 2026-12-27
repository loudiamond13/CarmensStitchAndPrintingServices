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
/// What the private Admins file holds: the three people, or the sentence that refuses it. A refusal is a fixed sentence and never holds
/// text from the file.
/// </summary>
internal sealed record RehearsalAdminsFile
{
    /// <summary>How many people the file must hold (17 D-35).</summary>
    public const int PeopleCount = 3;

    private const string Unreadable = "The Admins file could not be read.";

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
            return new() { Refusal = Unreadable };
        }

        var values = (await File.ReadAllLinesAsync(path, cancellationToken).ConfigureAwait(false)).Select(static line => line[(line.IndexOf('=', StringComparison.Ordinal) + 1)..].Trim()).ToList();
        return values.Count == PeopleCount * 3
            ? new() { People = [.. values.Chunk(3).Select(static person => new RehearsalPerson(person[0], person[1], person[2]))] }
            : new() { Refusal = Unreadable };
    }

    /// <summary>Gives only the type name, so no email or name is ever printed.</summary>
    /// <returns>The type name.</returns>
    public override string ToString() => nameof(RehearsalAdminsFile);
}

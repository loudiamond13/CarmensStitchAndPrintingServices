using System.Reflection;
using Csps.LegacyFitCheck.Source;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;

namespace Csps.LegacyFitCheck.Discovery;

/// <summary>
/// The counts-only shape of one column. A count that does not apply to the column kind is null. No value, sum, minimum or maximum
/// of an amount is ever held here.
/// </summary>
internal sealed record ColumnShape(
    string Table,
    string Column,
    string Kind,
    int Rows,
    int Nulls,
    int? Blanks,
    int? LongestText,
    int? EdgeSpaces,
    int? MoreThanTwoDecimals,
    int? Negatives,
    int? Zeros,
    int? WithTimePart,
    int? ManilaDayShift,
    int? EarliestYear,
    int? LatestYear,
    int? TrueCount,
    string? Note);

/// <summary>The shapes of every modeled column, and the distinct text values read to build them (in memory only, for the privacy check).</summary>
internal sealed record ColumnProfileResult(IReadOnlyList<ColumnShape> Shapes, IReadOnlyList<string> TextValues);

/// <summary>
/// Profiles every column of the model by counts only, with LINQ the server translates. Text values are read into memory for the
/// privacy check and never written. Secret columns get null counts only and their values are never read.
/// </summary>
internal static class ColumnProfile
{
    private const int ShortestNumberKept = 7;

    private static readonly MethodInfo EntityProfile = typeof(ColumnProfile).GetMethod(nameof(ProfileEntityAsync), BindingFlags.NonPublic | BindingFlags.Static)!;

    public static async Task<ColumnProfileResult> ProfileAsync(DbContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);

        var shapes = new List<ColumnShape>();
        var values = new HashSet<string>(StringComparer.Ordinal);
        var tables = context.Model.GetEntityTypes().Where(static entity => entity.GetTableName() is not null).OrderBy(static entity => entity.GetTableName(), StringComparer.Ordinal);
        foreach (var entity in tables)
        {
            var profile = (Task)EntityProfile.MakeGenericMethod(entity.ClrType).Invoke(null, [context, entity, shapes, values, cancellationToken])!;
            await profile.ConfigureAwait(false);
        }

        return new ColumnProfileResult(shapes, [.. values.Order(StringComparer.Ordinal)]);
    }

    private static async Task ProfileEntityAsync<T>(DbContext context, IEntityType entity, List<ColumnShape> shapes, HashSet<string> values, CancellationToken cancellationToken)
        where T : class
    {
        var table = entity.GetTableName()!;
        var set = context.Set<T>().AsNoTracking();
        var rows = await set.CountAsync(cancellationToken).ConfigureAwait(false);
        foreach (var property in entity.GetProperties())
        {
            var column = property.GetColumnName();
            var name = property.Name;
            var type = Nullable.GetUnderlyingType(property.ClrType) ?? property.ClrType;
            if (property.FindAnnotation(LegacyFullModel.CredentialAnnotation)?.Value is true)
            {
                var secretNulls = await set.CountAsync(row => EF.Property<string?>(row, name) == null, cancellationToken).ConfigureAwait(false);
                shapes.Add(new ColumnShape(table, column, "secret", rows, secretNulls, null, null, null, null, null, null, null, null, null, null, null, "secret column: null count only"));
                continue;
            }

            var note = property.FindAnnotation(LegacyFullModel.PersonAnnotation)?.Value is true ? "person column" : null;
            if (type == typeof(string))
            {
                shapes.Add(await TextShapeAsync(set, table, column, name, rows, note, values, cancellationToken).ConfigureAwait(false));
            }
            else
            {
                shapes.Add(new ColumnShape(table, column, type.Name.ToLowerInvariant(), rows, 0, null, null, null, null, null, null, null, null, null, null, null, note));
            }
        }
    }

    private static async Task<ColumnShape> TextShapeAsync<T>(IQueryable<T> set, string table, string column, string name, int rows, string? note, HashSet<string> values, CancellationToken cancellationToken)
        where T : class
    {
        var nulls = await set.CountAsync(row => EF.Property<string?>(row, name) == null, cancellationToken).ConfigureAwait(false);
        var blanks = await set.CountAsync(row => EF.Property<string?>(row, name) != null && EF.Property<string?>(row, name)!.Trim() == string.Empty, cancellationToken).ConfigureAwait(false);

        // Appending a letter makes the server count trailing spaces too, which its plain length leaves out.
        var longest = await set
            .Where(row => EF.Property<string?>(row, name) != null)
            .MaxAsync(row => (int?)((EF.Property<string?>(row, name) + "x").Length - 1), cancellationToken)
            .ConfigureAwait(false);
        var edgeSpaces = await set
            .CountAsync(row => EF.Property<string?>(row, name) != null && (EF.Property<string?>(row, name)!.StartsWith(' ') || EF.Property<string?>(row, name)!.EndsWith(' ')), cancellationToken)
            .ConfigureAwait(false);

        var read = await set
            .Select(row => EF.Property<string?>(row, name))
            .Where(value => value != null)
            .Distinct()
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);
        foreach (var value in read.OfType<string>().Where(IsWorthChecking))
        {
            values.Add(value);
        }

        return new ColumnShape(table, column, "text", rows, nulls, blanks, longest, edgeSpaces, null, null, null, null, null, null, null, null, note);
    }

    // A whitespace value cannot name anyone, and a short number would only collide with the counts in the file.
    private static bool IsWorthChecking(string value) =>
        !string.IsNullOrWhiteSpace(value) && (value.Length >= ShortestNumberKept || value.Any(static character => !char.IsDigit(character)));
}

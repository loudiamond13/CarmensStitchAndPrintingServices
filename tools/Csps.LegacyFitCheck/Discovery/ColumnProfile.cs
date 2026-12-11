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
    private const int ManilaShiftFromHour = 16;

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
            var shape = type switch
            {
                _ when type == typeof(string) => await TextShapeAsync(set, table, column, name, rows, note, values, cancellationToken).ConfigureAwait(false),
                _ when type == typeof(decimal) => await DecimalShapeAsync(set, table, column, name, rows, note, cancellationToken).ConfigureAwait(false),
                _ when type == typeof(int) => await IntShapeAsync(set, table, column, name, rows, note, cancellationToken).ConfigureAwait(false),
                _ when type == typeof(DateTime) => await DateShapeAsync(set, table, column, name, rows, note, cancellationToken).ConfigureAwait(false),
                _ when type == typeof(DateTimeOffset) => await OffsetShapeAsync(set, table, column, name, rows, note, cancellationToken).ConfigureAwait(false),
                _ when type == typeof(bool) => await FlagShapeAsync(set, table, column, name, rows, note, cancellationToken).ConfigureAwait(false),
                _ => throw new NotSupportedException($"No profile for the column type {type.Name}."),
            };
            shapes.Add(shape);
        }
    }

    private static async Task<ColumnShape> DecimalShapeAsync<T>(IQueryable<T> set, string table, string column, string name, int rows, string? note, CancellationToken cancellationToken)
        where T : class
    {
        var nulls = await set.CountAsync(row => EF.Property<decimal?>(row, name) == null, cancellationToken).ConfigureAwait(false);
        var moreThanTwoDecimals = await set.CountAsync(row => EF.Property<decimal?>(row, name) != null && EF.Property<decimal?>(row, name) != Math.Round(EF.Property<decimal?>(row, name)!.Value, 2), cancellationToken).ConfigureAwait(false);
        var negatives = await set.CountAsync(row => EF.Property<decimal?>(row, name) < 0, cancellationToken).ConfigureAwait(false);
        var zeros = await set.CountAsync(row => EF.Property<decimal?>(row, name) == 0, cancellationToken).ConfigureAwait(false);
        return new ColumnShape(table, column, "decimal", rows, nulls, null, null, null, moreThanTwoDecimals, negatives, zeros, null, null, null, null, null, note);
    }

    private static async Task<ColumnShape> IntShapeAsync<T>(IQueryable<T> set, string table, string column, string name, int rows, string? note, CancellationToken cancellationToken)
        where T : class
    {
        var nulls = await set.CountAsync(row => EF.Property<int?>(row, name) == null, cancellationToken).ConfigureAwait(false);
        var negatives = await set.CountAsync(row => EF.Property<int?>(row, name) < 0, cancellationToken).ConfigureAwait(false);
        var zeros = await set.CountAsync(row => EF.Property<int?>(row, name) == 0, cancellationToken).ConfigureAwait(false);
        return new ColumnShape(table, column, "int", rows, nulls, null, null, null, null, negatives, zeros, null, null, null, null, null, note);
    }

    // A stored time of 16:00 or later is the next day in Manila (UTC+8), which is where LegacyDates.ToManilaDate changes the date.
    private static async Task<ColumnShape> DateShapeAsync<T>(IQueryable<T> set, string table, string column, string name, int rows, string? note, CancellationToken cancellationToken)
        where T : class
    {
        var nulls = await set.CountAsync(row => EF.Property<DateTime?>(row, name) == null, cancellationToken).ConfigureAwait(false);
        var withTimePart = await set.CountAsync(row => EF.Property<DateTime?>(row, name) != null && EF.Property<DateTime?>(row, name)!.Value.TimeOfDay != TimeSpan.Zero, cancellationToken).ConfigureAwait(false);
        var dayShift = await set.CountAsync(row => EF.Property<DateTime?>(row, name) != null && EF.Property<DateTime?>(row, name)!.Value.Hour >= ManilaShiftFromHour, cancellationToken).ConfigureAwait(false);
        var earliest = await set.Where(row => EF.Property<DateTime?>(row, name) != null).MinAsync(row => (int?)EF.Property<DateTime?>(row, name)!.Value.Year, cancellationToken).ConfigureAwait(false);
        var latest = await set.Where(row => EF.Property<DateTime?>(row, name) != null).MaxAsync(row => (int?)EF.Property<DateTime?>(row, name)!.Value.Year, cancellationToken).ConfigureAwait(false);
        return new ColumnShape(table, column, "datetime", rows, nulls, null, null, null, null, null, null, withTimePart, dayShift, earliest, latest, null, note);
    }

    private static async Task<ColumnShape> OffsetShapeAsync<T>(IQueryable<T> set, string table, string column, string name, int rows, string? note, CancellationToken cancellationToken)
        where T : class
    {
        var nulls = await set.CountAsync(row => EF.Property<DateTimeOffset?>(row, name) == null, cancellationToken).ConfigureAwait(false);
        return new ColumnShape(table, column, "datetimeoffset", rows, nulls, null, null, null, null, null, null, null, null, null, null, null, note);
    }

    private static async Task<ColumnShape> FlagShapeAsync<T>(IQueryable<T> set, string table, string column, string name, int rows, string? note, CancellationToken cancellationToken)
        where T : class
    {
        var nulls = await set.CountAsync(row => EF.Property<bool?>(row, name) == null, cancellationToken).ConfigureAwait(false);
        var trueCount = await set.CountAsync(row => EF.Property<bool?>(row, name) == true, cancellationToken).ConfigureAwait(false);
        return new ColumnShape(table, column, "bool", rows, nulls, null, null, null, null, null, null, null, null, null, null, trueCount, note);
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

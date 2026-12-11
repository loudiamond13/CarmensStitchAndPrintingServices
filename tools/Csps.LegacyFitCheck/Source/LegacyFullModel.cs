using Microsoft.EntityFrameworkCore;

namespace Csps.LegacyFitCheck.Source;

/// <summary>One row of the legacy Orders table with every column, including who and when.</summary>
internal sealed class FullOrdersRow
{
    public int OrderId { get; set; }

    public string? OrderName { get; set; }

    public DateTime? OrderDate { get; set; }

    public decimal? TotalAmount { get; set; }

    public string? Note { get; set; }

    public string? CreatedBy { get; set; }

    public string? UpdatedBy { get; set; }

    public string? DeletedBy { get; set; }

    public bool? IsDeleted { get; set; }

    public decimal PaidAmount { get; set; }

    public decimal TotalDiscount { get; set; }

    public decimal TotalBalance { get; set; }

    public decimal TotalExpenses { get; set; }

    public int? OrderTypeId { get; set; }

    public int? StatusId { get; set; }
}

/// <summary>The Fluent mapping of the whole legacy database for discovery. The 7.1 fit-check model stays separate (<see cref="LegacyModel"/>).</summary>
internal static class LegacyFullModel
{
    /// <summary>Marks a column that holds a secret. Its values are never read into memory.</summary>
    public const string CredentialAnnotation = "Csps:Credential";

    /// <summary>Marks a who-and-when column that holds a person's name. Profiles show its shape, never its values.</summary>
    public const string PersonAnnotation = "Csps:Person";

    public static void Configure(ModelBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.Entity<FullOrdersRow>(entity =>
        {
            entity.ToTable("Orders");
            entity.HasKey(row => row.OrderId);
            entity.Property(row => row.OrderId).ValueGeneratedNever();
            entity.Property(row => row.OrderName).HasMaxLength(100);
            entity.Property(row => row.OrderDate).HasColumnType("datetime");
            entity.Property(row => row.TotalAmount).HasColumnType("money");
            entity.Property(row => row.Note).HasMaxLength(100);
            entity.Property(row => row.CreatedBy).HasMaxLength(50);
            entity.Property(row => row.UpdatedBy).HasMaxLength(50);
            entity.Property(row => row.DeletedBy).HasMaxLength(50);
            entity.Property(row => row.PaidAmount).HasColumnType("money");
            entity.Property(row => row.TotalDiscount).HasColumnType("money");
            entity.Property(row => row.TotalBalance).HasColumnType("money");
            entity.Property(row => row.TotalExpenses).HasColumnType("money");
        });
    }
}

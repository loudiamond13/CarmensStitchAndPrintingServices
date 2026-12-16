using Csps.Legacy.Shared.Source;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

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

/// <summary>One row of the legacy OrderItems table.</summary>
internal sealed class FullOrderItemsRow
{
    public int OrderItemId { get; set; }

    public int OrderId { get; set; }

    public string Description { get; set; } = string.Empty;

    public int Quantity { get; set; }

    public decimal Price { get; set; }

    public bool? IsDone { get; set; }

    public string CreatedBy { get; set; } = string.Empty;

    public string? UpdatedBy { get; set; }

    public DateTime? UpdatedDate { get; set; }

    public DateTime? CreatedDate { get; set; }
}

/// <summary>One row of the legacy Payments table.</summary>
internal sealed class FullPaymentsRow
{
    public int PaymentId { get; set; }

    public int OrderId { get; set; }

    public DateTime PaymentDate { get; set; }

    public string? PaidBy { get; set; }

    public string CreatedBy { get; set; } = string.Empty;

    public string? UpdatedBy { get; set; }

    public string? DeletedBy { get; set; }

    public bool? IsDeleted { get; set; }

    public decimal Amount { get; set; }

    public string PaidTo { get; set; } = string.Empty;

    public DateTime? UpdatedDate { get; set; }
}

/// <summary>One row of the legacy Discounts table.</summary>
internal sealed class FullDiscountsRow
{
    public int OrderDiscountId { get; set; }

    public int OrderId { get; set; }

    public string Description { get; set; } = string.Empty;

    public decimal Amount { get; set; }

    public string DiscountedBy { get; set; } = string.Empty;

    public string? UpdatedBy { get; set; }

    public DateTime? DiscountDate { get; set; }

    public DateTime? UpdateDate { get; set; }
}

/// <summary>One row of the legacy Expenses table (order and company expenses).</summary>
internal sealed class FullExpensesRow
{
    public int ExpenseId { get; set; }

    public int? OrderId { get; set; }

    public string Description { get; set; } = string.Empty;

    public DateTime? SpentDate { get; set; }

    public bool IsCompanyExpenses { get; set; }

    public decimal Amount { get; set; }

    public string PaidBy { get; set; } = string.Empty;

    public string? UpdatedBy { get; set; }

    public DateTime? UpdatedDate { get; set; }
}

/// <summary>One row of the legacy MoneyTransfers table.</summary>
internal sealed class FullMoneyTransfersRow
{
    public int MoneyTransfersId { get; set; }

    public string TransferFrom { get; set; } = string.Empty;

    public string TransferTo { get; set; } = string.Empty;

    public DateTime TransferDate { get; set; }

    public decimal TransferAmount { get; set; }

    public string? TransferBy { get; set; }

    public string? UpdatedBy { get; set; }

    public DateTime? UpdatedDate { get; set; }
}

/// <summary>One row of the legacy OrderImages table.</summary>
internal sealed class FullOrderImagesRow
{
    public int ImageId { get; set; }

    public int OrderId { get; set; }

    public string? ImageUrl { get; set; }

    public string? PublicId { get; set; }
}

/// <summary>One row of the legacy OrderTypes list.</summary>
internal sealed class FullOrderTypesRow
{
    public int OrderTypeId { get; set; }

    public string? OrderTypeName { get; set; }
}

/// <summary>One row of the legacy Statuses list.</summary>
internal sealed class FullStatusesRow
{
    public int StatusId { get; set; }

    public string? StatusName { get; set; }

    public string? StatusCategory { get; set; }
}

/// <summary>One row of the legacy AspNetUsers table. Its secret columns are in the model only, with no property here.</summary>
internal sealed class FullAspNetUsersRow : ILegacyPerson
{
    public string Id { get; set; } = string.Empty;

    public string? UserName { get; set; }

    public string? NormalizedUserName { get; set; }

    public string? Email { get; set; }

    public string? NormalizedEmail { get; set; }

    public bool EmailConfirmed { get; set; }

    public string? PhoneNumber { get; set; }

    public bool PhoneNumberConfirmed { get; set; }

    public bool TwoFactorEnabled { get; set; }

    public DateTimeOffset? LockoutEnd { get; set; }

    public bool LockoutEnabled { get; set; }

    public int AccessFailedCount { get; set; }

    public DateTime? CodeSentAt { get; set; }

    public string FirstName { get; set; } = string.Empty;

    public string LastName { get; set; } = string.Empty;
}

/// <summary>One row of the legacy AspNetRoles table.</summary>
internal sealed class FullAspNetRolesRow
{
    public string Id { get; set; } = string.Empty;

    public string? Name { get; set; }

    public string? NormalizedName { get; set; }
}

/// <summary>One row of the legacy AspNetUserRoles link table.</summary>
internal sealed class FullAspNetUserRolesRow
{
    public string UserId { get; set; } = string.Empty;

    public string RoleId { get; set; } = string.Empty;
}

/// <summary>One row of the legacy AspNetUserClaims table (empty in the real restore).</summary>
internal sealed class FullAspNetUserClaimsRow
{
    public int Id { get; set; }

    public string UserId { get; set; } = string.Empty;

    public string? ClaimType { get; set; }

    public string? ClaimValue { get; set; }
}

/// <summary>One row of the legacy AspNetRoleClaims table (empty in the real restore).</summary>
internal sealed class FullAspNetRoleClaimsRow
{
    public int Id { get; set; }

    public string RoleId { get; set; } = string.Empty;

    public string? ClaimType { get; set; }

    public string? ClaimValue { get; set; }
}

/// <summary>One row of the legacy AspNetUserLogins table (empty in the real restore).</summary>
internal sealed class FullAspNetUserLoginsRow
{
    public string LoginProvider { get; set; } = string.Empty;

    public string ProviderKey { get; set; } = string.Empty;

    public string? ProviderDisplayName { get; set; }

    public string UserId { get; set; } = string.Empty;
}

/// <summary>One row of the legacy AspNetUserTokens table (empty in the real restore). Its token value is in the model only, with no property here.</summary>
internal sealed class FullAspNetUserTokensRow
{
    public string UserId { get; set; } = string.Empty;

    public string LoginProvider { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;
}

/// <summary>One row of the legacy EF migration history.</summary>
internal sealed class FullEfMigrationsHistoryRow
{
    public string MigrationId { get; set; } = string.Empty;

    public string ProductVersion { get; set; } = string.Empty;
}

/// <summary>The Fluent mapping of the whole legacy database for discovery. The 7.1 fit-check model stays separate (<see cref="LegacyModel"/>).</summary>
internal static class LegacyFullModel
{
    /// <summary>Marks a column that holds a secret. Its values are never read into memory.</summary>
    public const string CredentialAnnotation = "Csps:Credential";

    /// <summary>Marks a who-and-when column that holds a person's name. Profiles show its shape, never its values.</summary>
    public const string PersonAnnotation = "Csps:Person";

    /// <summary>Marks the one credential column whose presence is counted for the user accounts. Only a null count may be taken from it.</summary>
    public const string PasswordAnnotation = "Csps:Password";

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
            Person(entity.Property(row => row.CreatedBy).HasMaxLength(50));
            Person(entity.Property(row => row.UpdatedBy).HasMaxLength(50));
            Person(entity.Property(row => row.DeletedBy).HasMaxLength(50));
            entity.Property(row => row.PaidAmount).HasColumnType("money");
            entity.Property(row => row.TotalDiscount).HasColumnType("money");
            entity.Property(row => row.TotalBalance).HasColumnType("money");
            entity.Property(row => row.TotalExpenses).HasColumnType("money");
        });

        builder.Entity<FullOrderItemsRow>(entity =>
        {
            entity.ToTable("OrderItems");
            entity.HasKey(row => row.OrderItemId);
            entity.Property(row => row.OrderItemId).ValueGeneratedNever();
            entity.Property(row => row.Description).HasMaxLength(100);
            entity.Property(row => row.Price).HasColumnType("money");
            Person(entity.Property(row => row.CreatedBy).HasMaxLength(50));
            Person(entity.Property(row => row.UpdatedBy).HasMaxLength(50));
            entity.Property(row => row.UpdatedDate).HasColumnType("datetime");
            entity.Property(row => row.CreatedDate).HasColumnType("datetime");
        });

        builder.Entity<FullPaymentsRow>(entity =>
        {
            entity.ToTable("Payments");
            entity.HasKey(row => row.PaymentId);
            entity.Property(row => row.PaymentId).ValueGeneratedNever();
            entity.Property(row => row.PaymentDate).HasColumnType("datetime");
            Person(entity.Property(row => row.PaidBy).HasMaxLength(30));
            Person(entity.Property(row => row.CreatedBy).HasMaxLength(50));
            Person(entity.Property(row => row.UpdatedBy).HasMaxLength(50));
            Person(entity.Property(row => row.DeletedBy).HasMaxLength(50));
            entity.Property(row => row.Amount).HasColumnType("money");
            Person(entity.Property(row => row.PaidTo).HasMaxLength(50));
            entity.Property(row => row.UpdatedDate).HasColumnType("datetime");
        });

        builder.Entity<FullDiscountsRow>(entity =>
        {
            entity.ToTable("Discounts");
            entity.HasKey(row => row.OrderDiscountId);
            entity.Property(row => row.OrderDiscountId).ValueGeneratedNever();
            entity.Property(row => row.Description).HasMaxLength(100);
            entity.Property(row => row.Amount).HasColumnType("money");
            Person(entity.Property(row => row.DiscountedBy).HasMaxLength(30));
            Person(entity.Property(row => row.UpdatedBy).HasMaxLength(30));
            entity.Property(row => row.DiscountDate).HasColumnType("datetime");
            entity.Property(row => row.UpdateDate).HasColumnType("datetime");
        });

        builder.Entity<FullExpensesRow>(entity =>
        {
            entity.ToTable("Expenses");
            entity.HasKey(row => row.ExpenseId);
            entity.Property(row => row.ExpenseId).ValueGeneratedNever();
            entity.Property(row => row.Description).HasMaxLength(100);
            entity.Property(row => row.SpentDate).HasColumnType("datetime");
            entity.Property(row => row.IsCompanyExpenses).HasColumnName("isCompanyExpenses");
            entity.Property(row => row.Amount).HasColumnType("money");
            Person(entity.Property(row => row.PaidBy).HasMaxLength(50));
            Person(entity.Property(row => row.UpdatedBy).HasMaxLength(50));
            entity.Property(row => row.UpdatedDate).HasColumnType("datetime");
        });

        builder.Entity<FullMoneyTransfersRow>(entity =>
        {
            entity.ToTable("MoneyTransfers");
            entity.HasKey(row => row.MoneyTransfersId);
            entity.Property(row => row.MoneyTransfersId).ValueGeneratedNever();
            Person(entity.Property(row => row.TransferFrom).HasMaxLength(50));
            Person(entity.Property(row => row.TransferTo).HasMaxLength(50));
            entity.Property(row => row.TransferDate).HasColumnType("datetime");
            entity.Property(row => row.TransferAmount).HasColumnType("money");
            Person(entity.Property(row => row.TransferBy).HasMaxLength(50));
            Person(entity.Property(row => row.UpdatedBy).HasMaxLength(50));
            entity.Property(row => row.UpdatedDate).HasColumnType("datetime");
        });

        builder.Entity<FullOrderImagesRow>(entity =>
        {
            entity.ToTable("OrderImages");
            entity.HasKey(row => row.ImageId);
            entity.Property(row => row.ImageId).ValueGeneratedNever();
            entity.Property(row => row.ImageUrl).HasMaxLength(400);
            entity.Property(row => row.PublicId).HasMaxLength(200);
        });

        builder.Entity<FullOrderTypesRow>(entity =>
        {
            entity.ToTable("OrderTypes");
            entity.HasKey(row => row.OrderTypeId);
            entity.Property(row => row.OrderTypeId).ValueGeneratedNever();
            entity.Property(row => row.OrderTypeName).HasMaxLength(50);
        });

        builder.Entity<FullStatusesRow>(entity =>
        {
            entity.ToTable("Statuses");
            entity.HasKey(row => row.StatusId);
            entity.Property(row => row.StatusId).ValueGeneratedNever();
            entity.Property(row => row.StatusName).HasMaxLength(30);
            entity.Property(row => row.StatusCategory).HasMaxLength(50);
        });

        builder.Entity<FullAspNetUsersRow>(entity =>
        {
            entity.ToTable("AspNetUsers");
            entity.HasKey(row => row.Id);
            entity.Property(row => row.Id).HasMaxLength(450);
            entity.Property(row => row.UserName).HasMaxLength(256);
            entity.Property(row => row.NormalizedUserName).HasMaxLength(256);
            entity.Property(row => row.Email).HasMaxLength(256);
            entity.Property(row => row.NormalizedEmail).HasMaxLength(256);
            Password(entity.Property<string>("PasswordHash"));
            Credential(entity.Property<string>("SecurityStamp"));
            Credential(entity.Property<string>("ConcurrencyStamp"));
            Credential(entity.Property<string>("LoginVerificationCode"));
        });

        builder.Entity<FullAspNetRolesRow>(entity =>
        {
            entity.ToTable("AspNetRoles");
            entity.HasKey(row => row.Id);
            entity.Property(row => row.Id).HasMaxLength(450);
            entity.Property(row => row.Name).HasMaxLength(256);
            entity.Property(row => row.NormalizedName).HasMaxLength(256);
            Credential(entity.Property<string>("ConcurrencyStamp"));
        });

        builder.Entity<FullAspNetUserRolesRow>(entity =>
        {
            entity.ToTable("AspNetUserRoles");
            entity.HasKey(row => new { row.UserId, row.RoleId });
            entity.Property(row => row.UserId).HasMaxLength(450);
            entity.Property(row => row.RoleId).HasMaxLength(450);
        });

        builder.Entity<FullAspNetUserClaimsRow>(entity =>
        {
            entity.ToTable("AspNetUserClaims");
            entity.HasKey(row => row.Id);
            entity.Property(row => row.Id).ValueGeneratedNever();
            entity.Property(row => row.UserId).HasMaxLength(450);
        });

        builder.Entity<FullAspNetRoleClaimsRow>(entity =>
        {
            entity.ToTable("AspNetRoleClaims");
            entity.HasKey(row => row.Id);
            entity.Property(row => row.Id).ValueGeneratedNever();
            entity.Property(row => row.RoleId).HasMaxLength(450);
        });

        builder.Entity<FullAspNetUserLoginsRow>(entity =>
        {
            entity.ToTable("AspNetUserLogins");
            entity.HasKey(row => new { row.LoginProvider, row.ProviderKey });
            entity.Property(row => row.LoginProvider).HasMaxLength(128);
            entity.Property(row => row.ProviderKey).HasMaxLength(128);
            entity.Property(row => row.UserId).HasMaxLength(450);
        });

        builder.Entity<FullAspNetUserTokensRow>(entity =>
        {
            entity.ToTable("AspNetUserTokens");
            entity.HasKey(row => new { row.UserId, row.LoginProvider, row.Name });
            entity.Property(row => row.UserId).HasMaxLength(450);
            entity.Property(row => row.LoginProvider).HasMaxLength(128);
            entity.Property(row => row.Name).HasMaxLength(128);
            Credential(entity.Property<string>("Value"));
        });

        builder.Entity<FullEfMigrationsHistoryRow>(entity =>
        {
            entity.ToTable("__EFMigrationsHistory");
            entity.HasKey(row => row.MigrationId);
            entity.Property(row => row.MigrationId).HasMaxLength(150);
            entity.Property(row => row.ProductVersion).HasMaxLength(32);
        });
    }

    private static void Person<T>(PropertyBuilder<T> property) => property.HasAnnotation(PersonAnnotation, true);

    private static void Password(PropertyBuilder<string> property)
    {
        Credential(property);
        property.HasAnnotation(PasswordAnnotation, true);
    }

    // A shadow property: the column is in the model, but no row type has a property for it, so no code can read its value off a row.
    private static void Credential(PropertyBuilder<string> property) => property.IsRequired(false).HasAnnotation(CredentialAnnotation, true);
}

using Microsoft.EntityFrameworkCore;

namespace Csps.Legacy.Shared.Source;

/// <summary>A row of sys.databases.</summary>
internal sealed class CatalogDatabaseRow
{
    public string Name { get; set; } = string.Empty;

    public int DatabaseId { get; set; }

    public byte CompatibilityLevel { get; set; }

    public bool IsReadOnly { get; set; }

    public DateTime CreateDate { get; set; }
}

/// <summary>A row of sys.tables.</summary>
internal sealed class CatalogTableRow
{
    public int ObjectId { get; set; }

    public string Name { get; set; } = string.Empty;

    public int SchemaId { get; set; }

    public bool IsMsShipped { get; set; }
}

/// <summary>A row of sys.partitions.</summary>
internal sealed class CatalogPartitionRow
{
    public int ObjectId { get; set; }

    public int IndexId { get; set; }

    public long Rows { get; set; }
}

/// <summary>A row of the index usage view of the server.</summary>
internal sealed class CatalogIndexUsageRow
{
    public short DatabaseId { get; set; }

    public int ObjectId { get; set; }

    public long UserUpdates { get; set; }
}

/// <summary>A row of INFORMATION_SCHEMA.COLUMNS: one column of one table.</summary>
internal sealed class LegacyColumn
{
    public string TableSchema { get; set; } = string.Empty;

    public string TableName { get; set; } = string.Empty;

    public string ColumnName { get; set; } = string.Empty;

    public string DataType { get; set; } = string.Empty;

    /// <summary>IS_NULLABLE: "YES" or "NO".</summary>
    public string IsNullable { get; set; } = string.Empty;

    public int? CharacterMaximumLength { get; set; }

    public byte? NumericPrecision { get; set; }

    public int? NumericScale { get; set; }

    public short? DatetimePrecision { get; set; }

    public int OrdinalPosition { get; set; }
}

/// <summary>A row of INFORMATION_SCHEMA.TABLE_CONSTRAINTS.</summary>
internal sealed class CatalogTableConstraintRow
{
    public string ConstraintSchema { get; set; } = string.Empty;

    public string ConstraintName { get; set; } = string.Empty;

    public string TableSchema { get; set; } = string.Empty;

    public string TableName { get; set; } = string.Empty;

    /// <summary>CONSTRAINT_TYPE, such as "PRIMARY KEY" or "FOREIGN KEY".</summary>
    public string ConstraintType { get; set; } = string.Empty;
}

/// <summary>A row of INFORMATION_SCHEMA.KEY_COLUMN_USAGE: one column of one key.</summary>
internal sealed class CatalogKeyColumnRow
{
    public string ConstraintSchema { get; set; } = string.Empty;

    public string ConstraintName { get; set; } = string.Empty;

    public string TableSchema { get; set; } = string.Empty;

    public string TableName { get; set; } = string.Empty;

    public string ColumnName { get; set; } = string.Empty;

    public int OrdinalPosition { get; set; }
}

/// <summary>A row of INFORMATION_SCHEMA.REFERENTIAL_CONSTRAINTS: one foreign key.</summary>
internal sealed class CatalogReferentialRow
{
    public string ConstraintSchema { get; set; } = string.Empty;

    public string ConstraintName { get; set; } = string.Empty;

    public string? UniqueConstraintSchema { get; set; }

    public string? UniqueConstraintName { get; set; }

    public string DeleteRule { get; set; } = string.Empty;
}

/// <summary>A row of sys.indexes.</summary>
internal sealed class CatalogIndexRow
{
    public int ObjectId { get; set; }

    public int IndexId { get; set; }

    public string? Name { get; set; }

    public bool IsUnique { get; set; }

    public bool IsPrimaryKey { get; set; }
}

/// <summary>A row of sys.index_columns. KeyOrdinal is 0 for an included column.</summary>
internal sealed class CatalogIndexColumnRow
{
    public int ObjectId { get; set; }

    public int IndexId { get; set; }

    public int ColumnId { get; set; }

    public byte KeyOrdinal { get; set; }
}

/// <summary>A row of sys.columns: the name behind a column id.</summary>
internal sealed class CatalogColumnRow
{
    public int ObjectId { get; set; }

    public int ColumnId { get; set; }

    public string Name { get; set; } = string.Empty;
}

/// <summary>A row of sys.schemas.</summary>
internal sealed class CatalogSchemaRow
{
    public int SchemaId { get; set; }

    public string Name { get; set; } = string.Empty;
}

/// <summary>A row of sys.objects. Only the name and the type letters are read, never a definition.</summary>
internal sealed class CatalogObjectRow
{
    public int ObjectId { get; set; }

    public string Name { get; set; } = string.Empty;

    public int SchemaId { get; set; }

    /// <summary>The type letters, such as "P", "V", "FN" or "TR".</summary>
    public string Type { get; set; } = string.Empty;

    public bool IsMsShipped { get; set; }
}

/// <summary>
/// A row of sys.foreign_key_columns: one column pair of a foreign key. The catalog calls the referencing (child) side "parent", so
/// ChildObjectId and ChildColumnId read parent_object_id and parent_column_id.
/// </summary>
internal sealed class CatalogForeignKeyColumnRow
{
    public int ConstraintObjectId { get; set; }

    public int ConstraintColumnId { get; set; }

    public int ChildObjectId { get; set; }

    public int ChildColumnId { get; set; }

    public int ReferencedObjectId { get; set; }

    public int ReferencedColumnId { get; set; }
}

/// <summary>Keyless views of the SQL Server catalog, read with LINQ only. They hold the write evidence and the column list.</summary>
internal static class CatalogViews
{
    public static void Configure(ModelBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.Entity<CatalogDatabaseRow>(entity =>
        {
            entity.HasNoKey();
            entity.ToView("databases", "sys");
            entity.Property(row => row.Name).HasColumnName("name");
            entity.Property(row => row.DatabaseId).HasColumnName("database_id");
            entity.Property(row => row.CompatibilityLevel).HasColumnName("compatibility_level");
            entity.Property(row => row.IsReadOnly).HasColumnName("is_read_only");
            entity.Property(row => row.CreateDate).HasColumnName("create_date");
        });

        builder.Entity<CatalogTableRow>(entity =>
        {
            entity.HasNoKey();
            entity.ToView("tables", "sys");
            entity.Property(row => row.ObjectId).HasColumnName("object_id");
            entity.Property(row => row.Name).HasColumnName("name");
            entity.Property(row => row.SchemaId).HasColumnName("schema_id");
            entity.Property(row => row.IsMsShipped).HasColumnName("is_ms_shipped");
        });

        builder.Entity<CatalogPartitionRow>(entity =>
        {
            entity.HasNoKey();
            entity.ToView("partitions", "sys");
            entity.Property(row => row.ObjectId).HasColumnName("object_id");
            entity.Property(row => row.IndexId).HasColumnName("index_id");
            entity.Property(row => row.Rows).HasColumnName("rows");
        });

        builder.Entity<CatalogIndexUsageRow>(entity =>
        {
            entity.HasNoKey();
            entity.ToView("dm_db_index_usage_stats", "sys");
            entity.Property(row => row.DatabaseId).HasColumnName("database_id");
            entity.Property(row => row.ObjectId).HasColumnName("object_id");
            entity.Property(row => row.UserUpdates).HasColumnName("user_updates");
        });

        builder.Entity<LegacyColumn>(entity =>
        {
            entity.HasNoKey();
            entity.ToView("COLUMNS", "INFORMATION_SCHEMA");
            entity.Property(row => row.TableSchema).HasColumnName("TABLE_SCHEMA");
            entity.Property(row => row.TableName).HasColumnName("TABLE_NAME");
            entity.Property(row => row.ColumnName).HasColumnName("COLUMN_NAME");
            entity.Property(row => row.DataType).HasColumnName("DATA_TYPE");
            entity.Property(row => row.IsNullable).HasColumnName("IS_NULLABLE");
            entity.Property(row => row.CharacterMaximumLength).HasColumnName("CHARACTER_MAXIMUM_LENGTH");
            entity.Property(row => row.NumericPrecision).HasColumnName("NUMERIC_PRECISION");
            entity.Property(row => row.NumericScale).HasColumnName("NUMERIC_SCALE");
            entity.Property(row => row.DatetimePrecision).HasColumnName("DATETIME_PRECISION");
            entity.Property(row => row.OrdinalPosition).HasColumnName("ORDINAL_POSITION");
        });

        builder.Entity<CatalogTableConstraintRow>(entity =>
        {
            entity.HasNoKey();
            entity.ToView("TABLE_CONSTRAINTS", "INFORMATION_SCHEMA");
            entity.Property(row => row.ConstraintSchema).HasColumnName("CONSTRAINT_SCHEMA");
            entity.Property(row => row.ConstraintName).HasColumnName("CONSTRAINT_NAME");
            entity.Property(row => row.TableSchema).HasColumnName("TABLE_SCHEMA");
            entity.Property(row => row.TableName).HasColumnName("TABLE_NAME");
            entity.Property(row => row.ConstraintType).HasColumnName("CONSTRAINT_TYPE");
        });

        builder.Entity<CatalogKeyColumnRow>(entity =>
        {
            entity.HasNoKey();
            entity.ToView("KEY_COLUMN_USAGE", "INFORMATION_SCHEMA");
            entity.Property(row => row.ConstraintSchema).HasColumnName("CONSTRAINT_SCHEMA");
            entity.Property(row => row.ConstraintName).HasColumnName("CONSTRAINT_NAME");
            entity.Property(row => row.TableSchema).HasColumnName("TABLE_SCHEMA");
            entity.Property(row => row.TableName).HasColumnName("TABLE_NAME");
            entity.Property(row => row.ColumnName).HasColumnName("COLUMN_NAME");
            entity.Property(row => row.OrdinalPosition).HasColumnName("ORDINAL_POSITION");
        });

        builder.Entity<CatalogReferentialRow>(entity =>
        {
            entity.HasNoKey();
            entity.ToView("REFERENTIAL_CONSTRAINTS", "INFORMATION_SCHEMA");
            entity.Property(row => row.ConstraintSchema).HasColumnName("CONSTRAINT_SCHEMA");
            entity.Property(row => row.ConstraintName).HasColumnName("CONSTRAINT_NAME");
            entity.Property(row => row.UniqueConstraintSchema).HasColumnName("UNIQUE_CONSTRAINT_SCHEMA");
            entity.Property(row => row.UniqueConstraintName).HasColumnName("UNIQUE_CONSTRAINT_NAME");
            entity.Property(row => row.DeleteRule).HasColumnName("DELETE_RULE");
        });

        builder.Entity<CatalogIndexRow>(entity =>
        {
            entity.HasNoKey();
            entity.ToView("indexes", "sys");
            entity.Property(row => row.ObjectId).HasColumnName("object_id");
            entity.Property(row => row.IndexId).HasColumnName("index_id");
            entity.Property(row => row.Name).HasColumnName("name");
            entity.Property(row => row.IsUnique).HasColumnName("is_unique");
            entity.Property(row => row.IsPrimaryKey).HasColumnName("is_primary_key");
        });

        builder.Entity<CatalogIndexColumnRow>(entity =>
        {
            entity.HasNoKey();
            entity.ToView("index_columns", "sys");
            entity.Property(row => row.ObjectId).HasColumnName("object_id");
            entity.Property(row => row.IndexId).HasColumnName("index_id");
            entity.Property(row => row.ColumnId).HasColumnName("column_id");
            entity.Property(row => row.KeyOrdinal).HasColumnName("key_ordinal");
        });

        builder.Entity<CatalogColumnRow>(entity =>
        {
            entity.HasNoKey();
            entity.ToView("columns", "sys");
            entity.Property(row => row.ObjectId).HasColumnName("object_id");
            entity.Property(row => row.ColumnId).HasColumnName("column_id");
            entity.Property(row => row.Name).HasColumnName("name");
        });

        builder.Entity<CatalogSchemaRow>(entity =>
        {
            entity.HasNoKey();
            entity.ToView("schemas", "sys");
            entity.Property(row => row.SchemaId).HasColumnName("schema_id");
            entity.Property(row => row.Name).HasColumnName("name");
        });

        builder.Entity<CatalogObjectRow>(entity =>
        {
            entity.HasNoKey();
            entity.ToView("objects", "sys");
            entity.Property(row => row.ObjectId).HasColumnName("object_id");
            entity.Property(row => row.Name).HasColumnName("name");
            entity.Property(row => row.SchemaId).HasColumnName("schema_id");
            entity.Property(row => row.Type).HasColumnName("type");
            entity.Property(row => row.IsMsShipped).HasColumnName("is_ms_shipped");
        });

        builder.Entity<CatalogForeignKeyColumnRow>(entity =>
        {
            entity.HasNoKey();
            entity.ToView("foreign_key_columns", "sys");
            entity.Property(row => row.ConstraintObjectId).HasColumnName("constraint_object_id");
            entity.Property(row => row.ConstraintColumnId).HasColumnName("constraint_column_id");
            entity.Property(row => row.ChildObjectId).HasColumnName("parent_object_id");
            entity.Property(row => row.ChildColumnId).HasColumnName("parent_column_id");
            entity.Property(row => row.ReferencedObjectId).HasColumnName("referenced_object_id");
            entity.Property(row => row.ReferencedColumnId).HasColumnName("referenced_column_id");
        });
    }
}

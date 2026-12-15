using Csps.Legacy.Shared.Source;
using Csps.LegacyFitCheck.Source;
using Microsoft.Data.SqlClient;

namespace Csps.LegacyFitCheck.Tests;

/// <summary>The live-copy guard allows only the one name owner ruling D-21 gives, on LocalDB, and a disposable test database.</summary>
public sealed class LiveCopySourceTests
{
    private const string TestName = "CSPS_Test_3f2504e0-4f89-41d3-9a0c-0305e82c3301";

    [Fact]
    public void TheFixedConnectionStringIsAllowed()
    {
        LiveCopySource.DatabaseName.ShouldBe("CSPS_RestoreDrill");
        var check = LiveCopySource.Check(LiveCopySource.ConnectionString);

        check.Allowed.ShouldBeTrue(check.Reason);
        var builder = new SqlConnectionStringBuilder(LiveCopySource.ConnectionString);
        builder.InitialCatalog.ShouldBe("CSPS_RestoreDrill");
        builder.DataSource.ShouldBe(@"(localdb)\MSSQLLocalDB");
        builder.Pooling.ShouldBeFalse();
    }

    [Theory]
    [InlineData(@"Data Source=(localdb)\MSSQLLocalDB;Initial Catalog=CSPS_Test_3f2504e0-4f89-41d3-9a0c-0305e82c3301;Integrated Security=true")]
    [InlineData(@"Server=(LocalDB)\mssqllocaldb;Database=CSPS_Test_3f2504e0-4f89-41d3-9a0c-0305e82c3301;Integrated Security=true")]
    [InlineData("Data Source=127.0.0.1,14330;Initial Catalog=CSPS_Test_3f2504e0-4f89-41d3-9a0c-0305e82c3301;User ID=test-user;Password=test-only-value")]
    [InlineData(@"Data Source=(localdb)\MSSQLLocalDB;Initial Catalog=csps_restoredrill;Integrated Security=true")]
    public void AnAllowedTargetPasses(string connectionString)
    {
        var check = LiveCopySource.Check(connectionString);

        check.Allowed.ShouldBeTrue(check.Reason);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("this is not a connection string")]
    [InlineData(@"Data Source=(localdb)\MSSQLLocalDB;Initial Catalog=CSPS_Dev;Integrated Security=true")]
    [InlineData(@"Data Source=(localdb)\MSSQLLocalDB;Initial Catalog=CSPS_E2E;Integrated Security=true")]
    [InlineData(@"Data Source=(localdb)\MSSQLLocalDB;Initial Catalog=BetsLLC_Dev;Integrated Security=true")]
    [InlineData(@"Data Source=(localdb)\MSSQLLocalDB;Initial Catalog=master;Integrated Security=true")]
    [InlineData(@"Data Source=(localdb)\MSSQLLocalDB;Initial Catalog=CSPS_Legacy_Restore;Integrated Security=true")]
    [InlineData(@"Data Source=(localdb)\MSSQLLocalDB;Integrated Security=true")]
    [InlineData("Data Source=127.0.0.1,14330;Initial Catalog=CSPS_RestoreDrill;User ID=test-user;Password=test-only-value")]
    [InlineData(@"Data Source=(localdb)\CSPS;Initial Catalog=CSPS_RestoreDrill;Integrated Security=true")]
    [InlineData("Data Source=secret-host-7q.example.invalid;Initial Catalog=CSPS_RestoreDrill;Integrated Security=true")]
    [InlineData(@"Data Source=(localdb)\MSSQLLocalDB;AttachDBFilename=C:\secret-7q\drill.mdf;Initial Catalog=CSPS_RestoreDrill;Integrated Security=true")]
    [InlineData(@"Data Source=(localdb)\MSSQLLocalDB;Failover Partner=secret-host-7q.example.invalid;Initial Catalog=CSPS_RestoreDrill;Integrated Security=true")]
    [InlineData(@"Data Source=(localdb)\MSSQLLocalDB;Initial Catalog=CSPS_RestoreDrill2;Integrated Security=true")]
    public void ARefusedTargetFailsWithAFixedReason(string? connectionString)
    {
        var check = LiveCopySource.Check(connectionString);

        check.Allowed.ShouldBeFalse();
        check.Reason.ShouldNotBeNullOrWhiteSpace();
        check.Reason.ShouldNotContain("secret-host-7q");
        check.Reason.ShouldNotContain("secret-7q");
        check.Reason.ShouldNotContain("test-only-value");
        check.Reason.ShouldNotContain("CSPS_Dev");
        check.Reason.ShouldNotContain("BetsLLC");
    }

    [Fact]
    public void TheRefusalNamesTheOneAllowedDatabase()
    {
        var check = LiveCopySource.Check(@"Data Source=(localdb)\MSSQLLocalDB;Initial Catalog=CSPS_Dev;Integrated Security=true");

        check.Reason.ShouldBe("The live copy must be CSPS_RestoreDrill on LocalDB or a disposable CSPS_Test database. Every other database is refused.");
    }

    [Fact]
    public void TheRestoreGuardAndTheLiveCopyGuardNeverAllowEachOthersName()
    {
        LegacySource.Check(LiveCopySource.ConnectionString).Allowed.ShouldBeFalse();
        LiveCopySource.Check(LegacySource.ConnectionString).Allowed.ShouldBeFalse();
    }

    [Fact]
    public void PrepareForcesNoPoolingAndTheAppName()
    {
        var connectionString = $@"Data Source=(localdb)\MSSQLLocalDB;Initial Catalog={TestName};Integrated Security=true;Pooling=true;Application Name=Other";

        LiveCopySource.Check(connectionString).Allowed.ShouldBeTrue();
        var prepared = new SqlConnectionStringBuilder(LiveCopySource.Prepare(connectionString));

        prepared.Pooling.ShouldBeFalse();
        prepared.ApplicationName.ShouldBe("Csps.LegacyFitCheck");
        prepared.InitialCatalog.ShouldBe(TestName);
    }
}

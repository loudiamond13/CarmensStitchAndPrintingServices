namespace Csps.LegacyFitCheck.Tests;

public sealed class ProgramTests
{
    // Each list is refused before the repository folder is looked up and before any connection is made.
    [Theory]
    [InlineData("--source", "x")]
    [InlineData("schema", "x")]
    [InlineData("Schema")]
    [InlineData("unknown")]
    [InlineData("review")]
    [InlineData("review", "--database", "CSPS_Dev")]
    public async Task AnyArgumentListOtherThanNoneOrSchemaIsAUsageErrorBeforeAnythingConnects(params string[] args)
    {
        using var output = new StringWriter();
        using var error = new StringWriter();

        var exit = await Program.RunAsync(args, output, error, TestContext.Current.CancellationToken);

        exit.ShouldBe(Program.UsageError);
        error.ToString().ShouldStartWith("Usage:");
        error.ToString().ShouldContain("schema");
        output.ToString().ShouldBeEmpty();
    }
}

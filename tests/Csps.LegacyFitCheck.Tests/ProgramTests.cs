namespace Csps.LegacyFitCheck.Tests;

public sealed class ProgramTests
{
    // Each list is refused before the repository folder is looked up and before any connection is made.
    [Theory]
    [InlineData("--source", "x")]
    [InlineData("schema", "x")]
    [InlineData("Schema")]
    [InlineData("unknown")]
    [InlineData("review", "x")]
    [InlineData("review", "--database", "CSPS_Dev")]
    [InlineData("Review")]
    public async Task AnyArgumentListOtherThanNoneOrAFixedVerbIsAUsageErrorBeforeAnythingConnects(params string[] args)
    {
        using var output = new StringWriter();
        using var error = new StringWriter();

        var exit = await Program.RunAsync(args, output, error, TestContext.Current.CancellationToken);

        exit.ShouldBe(Program.UsageError);
        error.ToString().ShouldStartWith("Usage:");
        error.ToString().ShouldContain("schema");
        error.ToString().ShouldContain("review");
        output.ToString().ShouldBeEmpty();
    }

    // The verbs are not run here: they would read the real databases.
    [Theory]
    [InlineData("schema")]
    [InlineData("review")]
    public void EachFixedVerbIsAccepted(string verb) => Program.Accepts([verb]).ShouldBeTrue();

    [Fact]
    public void NoArgumentsRunTheFitCheckAndIsAccepted() => Program.Accepts([]).ShouldBeTrue();

    [Theory]
    [InlineData("review", "x")]
    [InlineData("Review")]
    [InlineData("schema", "review")]
    public void AnythingElseIsNotAccepted(params string[] args) => Program.Accepts(args).ShouldBeFalse();
}

using System.Globalization;
using Csps.Legacy.Shared.Mapping;

namespace Csps.Legacy.SharedTests;

/// <summary>16 D-02: only trimming and two-decimal storage are automatic, and both are listed. Anything else that does not fit is rejected, never cut or rounded.</summary>
public sealed class LegacyValuesTests
{
    [Fact]
    public void AMoneyValueWithTwoDecimalsIsKept()
    {
        var result = LegacyValues.Money(12.34m);

        result.State.ShouldBe(ValueState.Kept);
        result.Value.ShouldBe(12.34m);
        result.ReasonKey.ShouldBeNull();
    }

    [Theory]
    [InlineData("12.3400", "12.34")]
    [InlineData("12.3000", "12.30")]
    [InlineData("0.0000", "0.00")]
    [InlineData("1250.5000", "1250.50")]
    public void ZerosInTheThirdAndFourthDecimalsAreDroppedAndListedAsTransformed(string stored, string expected)
    {
        var result = LegacyValues.Money(decimal.Parse(stored, CultureInfo.InvariantCulture));

        result.State.ShouldBe(ValueState.Transformed);
        result.ReasonKey.ShouldBe(LegacyReasons.MoneyTwoDecimals);
        result.Value.ShouldBe(decimal.Parse(expected, CultureInfo.InvariantCulture));
        result.Value.Scale.ShouldBe((byte)2);
    }

    [Theory]
    [InlineData("12.3450")]
    [InlineData("12.3401")]
    [InlineData("0.0001")]
    [InlineData("12.345")]
    public void ANonzeroThirdOrFourthDecimalIsRejectedNeverRounded(string stored)
    {
        var amount = decimal.Parse(stored, CultureInfo.InvariantCulture);

        var result = LegacyValues.Money(amount);

        result.State.ShouldBe(ValueState.Rejected);
        result.ReasonKey.ShouldBe(LegacyReasons.MoneyExtraDecimals);
        result.Value.ShouldBe(amount);
    }

    [Fact]
    public void TextIsKeptAsGiven()
    {
        var result = LegacyValues.Text("Team jersey", 100);

        result.State.ShouldBe(ValueState.Kept);
        result.Value.ShouldBe("Team jersey");
    }

    [Theory]
    [InlineData("  Team jersey", "Team jersey")]
    [InlineData("Team jersey  ", "Team jersey")]
    [InlineData("\t Team jersey \r\n", "Team jersey")]
    public void SpacesAtTheEdgesAreTrimmedAndListed(string given, string expected)
    {
        var result = LegacyValues.Text(given, 100);

        result.State.ShouldBe(ValueState.Transformed);
        result.ReasonKey.ShouldBe(LegacyReasons.TextTrimmed);
        result.Value.ShouldBe(expected);
    }

    [Fact]
    public void SpacesInsideTheTextAreNotTouched()
    {
        LegacyValues.Text("Team  jersey", 100).Value.ShouldBe("Team  jersey");
    }

    [Fact]
    public void TextOfExactlyTheLimitIsKeptAndOneOverIsRejected()
    {
        LegacyValues.Text(new string('a', 500), 500).State.ShouldBe(ValueState.Kept);

        var over = LegacyValues.Text(new string('a', 501), 500);

        over.State.ShouldBe(ValueState.Rejected);
        over.ReasonKey.ShouldBe(LegacyReasons.TextTooLong);
        over.Value.Length.ShouldBe(501);
    }

    [Fact]
    public void TheLimitIsMeasuredAfterTrimming()
    {
        var result = LegacyValues.Text(" " + new string('a', 500) + " ", 500);

        result.State.ShouldBe(ValueState.Transformed);
        result.Value.Length.ShouldBe(500);
    }

    [Fact]
    public void LettersOutsideAsciiAndThePesoSignAreKeptExactly()
    {
        var given = "Ñandú ₱500 田中";

        var result = LegacyValues.Text("  " + given + " ", 500);

        result.Value.ShouldBe(given);
        result.Value.ToCharArray().ShouldBe(given.ToCharArray());
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public void MissingTextIsAnEmptyKeptValue(string? given)
    {
        var result = LegacyValues.Text(given, 100);

        result.State.ShouldBe(ValueState.Kept);
        result.Value.ShouldBeEmpty();
    }

    [Fact]
    public void TextOfOnlySpacesIsTrimmedToEmptyAndListed()
    {
        var result = LegacyValues.Text("   ", 100);

        result.State.ShouldBe(ValueState.Transformed);
        result.Value.ShouldBeEmpty();
    }
}

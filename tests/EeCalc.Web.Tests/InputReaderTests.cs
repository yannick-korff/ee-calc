namespace EeCalc.Web.Tests;

public class InputReaderTests
{
    [Fact]
    public void AValidNumberGivesNoMessage()
    {
        Assert.True(InputReader.TryReadPositive("2.5", "distance", out double distance, out string? message));
        Assert.Equal(2.5, distance);
        Assert.Null(message);
    }

    [Theory]
    [InlineData("0")]
    [InlineData("-1")]
    public void ANumberThatIsNotPositiveGivesTheRangeMessageWithTheName(string text)
    {
        Assert.False(InputReader.TryReadPositive(text, "distance", out _, out string? message));
        Assert.Equal("The distance must be greater than zero.", message);
    }

    [Theory]
    [InlineData("abc")]
    [InlineData("")]
    [InlineData("5m")]
    public void ATextThatIsNoNumberSaysSoAndNotThatItIsTooSmall(string text)
    {
        Assert.False(InputReader.TryReadPositive(text, "distance", out _, out string? message));
        Assert.Equal(InputReader.NotANumberMessage("distance"), message);
        Assert.StartsWith("The distance is not a number.", message);
    }

    [Fact]
    public void AHintFollowsTheMessage()
    {
        Assert.False(InputReader.TryReadNumber("x", "cable loss", out _, out string? message, hint: "Use 0 if there is no cable."));
        Assert.Equal($"{InputReader.NotANumberMessage("cable loss")} Use 0 if there is no cable.", message);
    }

    [Theory]
    [InlineData("6 %", 6)]
    [InlineData("6%", 6)]
    [InlineData("6", 6)]
    public void APercentSignIsAccepted(string text, double expected)
    {
        Assert.True(InputReader.TryReadPercent(text, "duty cycle", out double percent, out _));
        Assert.Equal(expected, percent);
        Assert.True(InputReader.TryReadFraction(text, "efficiency", out double fraction, out _));
        Assert.Equal(expected / 100, fraction, 1e-12);
    }

    [Fact]
    public void ANegativeNumberIsANumber()
    {
        Assert.True(InputReader.TryReadNumber("-3", "level", out double level, out _));
        Assert.Equal(-3, level);
    }

    [Fact]
    public void AValueWithAUnitIsConvertedIntoTheSiUnit()
    {
        Assert.True(InputReader.TryReadPositive("100", "MHz", UnitOption.Frequency, "frequency", out double frequencyHz, out _));
        Assert.Equal(100e6, frequencyHz);
    }

    [Fact]
    public void AValueThatOverflowsInTheSiUnitIsOutsideTheRange()
    {
        // 1e308 kV is a valid number, but 1e311 V is infinite for a double.
        Assert.False(InputReader.TryReadPositive("1e308", "kV", UnitOption.Voltage, "voltage", out _, out string? message));
        Assert.Equal("The inputs are outside the range that can be calculated.", message);
    }
}

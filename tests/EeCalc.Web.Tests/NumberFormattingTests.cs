using EeCalc.Core;

namespace EeCalc.Web.Tests;

/// <summary>
/// Parsing and formatting of numbers, which every card uses.
/// </summary>
public class NumberFormattingTests
{
    [Theory]
    [InlineData("1.5", 1.5)]
    [InlineData("1,5", 1.5)]
    [InlineData("−3", -3)]       // the typographic minus from the hints
    [InlineData("1e−3", 1e-3)]
    [InlineData(" 42 ", 42)]
    public void NumbersAreParsedInTheUsualForms(string text, double expected)
    {
        Assert.True(NumberFormatting.TryParse(text, out double value));
        Assert.Equal(expected, value, 1e-12);
    }

    [Theory]
    [InlineData("10k", 10e3)]
    [InlineData("10 k", 10e3)]
    [InlineData("2.2K", 2.2e3)]
    [InlineData("4.7u", 4.7e-6)]
    [InlineData("4.7µ", 4.7e-6)]
    [InlineData("100n", 100e-9)]
    [InlineData("22p", 22e-12)]
    [InlineData("1M", 1e6)]
    [InlineData("1G", 1e9)]
    [InlineData("-2.2n", -2.2e-9)]
    [InlineData("1,5k", 1.5e3)]
    public void ANumberMayEndWithAnSiPrefix(string text, double expected)
    {
        Assert.True(NumberFormatting.TryParse(text, out double value));
        Assert.Equal(expected, value, Math.Abs(expected) * 1e-12);
    }

    [Theory]
    [InlineData("4k7", 4.7e3)]
    [InlineData("4R7", 4.7)]
    [InlineData("0R1", 0.1)]
    [InlineData("47R", 47)]
    [InlineData("2M2", 2.2e6)]
    [InlineData("4n7", 4.7e-9)]
    [InlineData("4µ7", 4.7e-6)]
    public void TheRkmCodeOfPartsIsRead(string text, double expected)
    {
        Assert.True(NumberFormatting.TryParse(text, out double value));
        Assert.Equal(expected, value, Math.Abs(expected) * 1e-12);
    }

    [Theory]
    [InlineData("")]
    [InlineData("abc")]
    [InlineData("1e400")]
    [InlineData("NaN")]
    [InlineData("5m")]      // metre or milli: left out on purpose
    [InlineData("4.7k7")]   // RKM has plain digits on both sides
    [InlineData("1kk")]
    [InlineData("k")]
    [InlineData("1ek")]
    public void InvalidOrInfiniteNumbersAreRejected(string text)
    {
        Assert.False(NumberFormatting.TryParse(text, out _));
    }

    [Theory]
    [InlineData(0.0047, "4700", "µF")]
    [InlineData(0.5, "500000", "µF")]
    [InlineData(2, "2", "F")]
    [InlineData(4.7e-9, "4.7", "nF")]
    public void ACapacitanceIsNeverShownInMilliFarad(double value, string expectedValue, string expectedUnit)
    {
        Assert.Equal((expectedValue, expectedUnit), NumberFormatting.FormatWithPrefix(value, "F"));
    }

    [Theory]
    [InlineData(999999.7, "1.000E+6")]
    [InlineData(999999.4, "999999")]
    [InlineData(0.000999, "9.990E−4")]
    [InlineData(123.456789, "123.457")]
    public void LinearValuesAreRoundedBeforeTheFormIsChosen(double value, string expected)
    {
        Assert.Equal(expected, NumberFormatting.Format(value, Scale.Linear));
    }

    [Theory]
    [InlineData(0.9999996, "1", "V")]
    [InlineData(0.9999994, "999.999", "mV")]
    [InlineData(1500, "1.5", "kV")]
    public void ThePrefixFollowsTheRoundedValue(double value, string expectedValue, string expectedUnit)
    {
        Assert.Equal((expectedValue, expectedUnit), NumberFormatting.FormatWithPrefix(value, "V"));
    }

    [Fact]
    public void AShortChartLabelIsRoundedBeforeThePrefixToo()
    {
        Assert.Equal("1 V", NumberFormatting.FormatShort(0.99996, "V"));
        Assert.Equal("223.6 mV", NumberFormatting.FormatShort(0.2236068, "V"));
    }

    [Theory]
    [InlineData(double.PositiveInfinity, "∞")]
    [InlineData(double.NegativeInfinity, "−∞")]
    [InlineData(-0.001, "0.00")]
    [InlineData(3.0103, "3.01")]
    public void DecibelValuesHaveTwoDecimals(double value, string expected)
    {
        Assert.Equal(expected, NumberFormatting.Format(value, Scale.Logarithmic));
    }

    [Theory]
    [InlineData(3000, 4000, "Ω", "3 + j4", "kΩ")]
    [InlineData(3, -4, "", "3 − j4", "")]
    [InlineData(0.002, 0, "A", "2 + j0", "mA")]
    [InlineData(5000, 3000, "", "5000 + j3000", "")]
    public void AComplexValueSharesOnePrefixForBothParts(double real, double imaginary, string baseUnit, string expectedValue, string expectedUnit)
    {
        Assert.Equal((expectedValue, expectedUnit), NumberFormatting.FormatComplex(new System.Numerics.Complex(real, imaginary), baseUnit));
    }

    [Fact]
    public void RoundingNoiseInAComplexPartIsShownAsZero()
    {
        // The imaginary part of a series circuit exactly at resonance is about 1e-15 of the real part.
        Assert.Equal(("10 + j0", "Ω"), NumberFormatting.FormatComplex(new System.Numerics.Complex(10, 3e-15), "Ω"));
    }

    [Theory]
    [InlineData(-36.8699, "−36.87")]
    [InlineData(-0.001, "0.00")]
    [InlineData(180, "180.00")]
    public void AnAngleHasTwoDecimals(double angleDegree, string expected)
    {
        Assert.Equal(expected, NumberFormatting.FormatAngle(angleDegree));
    }
}

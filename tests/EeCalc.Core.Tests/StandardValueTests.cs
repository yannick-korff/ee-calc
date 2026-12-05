using EeCalc.Core;

namespace EeCalc.Core.Tests;

public class StandardValueTests
{
    [Theory]
    [InlineData(73, ESeries.E24, 75)]
    [InlineData(71.15, ESeries.E24, 68)]
    [InlineData(97, ESeries.E24, 100)]
    [InlineData(0.0047, ESeries.E6, 0.0047)]
    [InlineData(712, ESeries.E96, 715)]
    public void TheNearestValueIsChosenByRatio(double value, ESeries series, double expected)
    {
        Assert.Equal(expected, StandardValue.Nearest(value, series), expected * 1e-9);
    }

    [Theory]
    [InlineData(312, ESeries.E12, 330)]
    [InlineData(330, ESeries.E12, 330)]
    [InlineData(150.0000001, ESeries.E12, 150)]
    [InlineData(830, ESeries.E12, 1000)]
    public void TheNextValueIsNeverBelow(double value, ESeries series, double expected)
    {
        Assert.Equal(expected, StandardValue.NextAtOrAbove(value, series), expected * 1e-9);
    }

    [Fact]
    public void TheValuesBetweenTwoLimitsSpanTheDecades()
    {
        IReadOnlyList<double> values = StandardValue.Between(80, 1200, ESeries.E6);

        Assert.Equal([100, 150, 220, 330, 470, 680, 1000], values.Select(value => Math.Round(value, 6)));
    }
}

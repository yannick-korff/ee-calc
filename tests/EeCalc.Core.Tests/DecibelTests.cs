using EeCalc.Core;

namespace EeCalc.Core.Tests;

public class DecibelTests
{
    [Fact]
    public void DoublingTheAmplitudeGivesAbout6Decibel()
    {
        Assert.Equal(6.0206, Decibel.FromAmplitudeRatio(2), 0.0001);
    }

    [Fact]
    public void DoublingThePowerGivesAbout3Decibel()
    {
        Assert.Equal(3.0103, Decibel.FromPowerRatio(2), 0.0001);
    }

    [Fact]
    public void TwentyDecibelAreAnAmplitudeRatioOf10AndAPowerRatioOf100()
    {
        Assert.Equal(10, Decibel.ToAmplitudeRatio(20), 1e-12);
        Assert.Equal(100, Decibel.ToPowerRatio(20), 1e-12);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    public void RatiosThatAreNotPositiveAndFiniteAreRejected(double ratio)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => Decibel.FromAmplitudeRatio(ratio));
        Assert.Throws<ArgumentOutOfRangeException>(() => Decibel.FromPowerRatio(ratio));
    }
}

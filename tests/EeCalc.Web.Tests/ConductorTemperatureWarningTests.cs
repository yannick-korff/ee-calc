using EeCalc.Core;
using EeCalc.Web.Cards;

namespace EeCalc.Web.Tests;

/// <summary>
/// The checks of the conductor temperature that the conductor, voltage drop and fault loop cards share.
/// </summary>
public class ConductorTemperatureWarningTests
{
    /// <summary>
    /// Copper with α₂₀ = 0.00393 1/K reaches ρ = 0 at 20 °C − 1/α₂₀ = 20 °C − 254.45 °C = −234.45 °C.
    /// </summary>
    [Fact]
    public void TheErrorNamesThePointWhereCopperReachesZeroResistivity()
    {
        Assert.Equal(
            "The conductor temperature must be above −234.5 °C, where the linear model gives ρ = 0.",
            ConductorTemperatureWarning.ErrorFor(ConductorMaterial.Copper, -240, "conductor temperature"));
    }

    [Fact]
    public void ATemperatureAboveThatPointIsNoError()
    {
        Assert.Null(ConductorTemperatureWarning.ErrorFor(ConductorMaterial.Copper, -234, "temperature"));
    }

    [Theory]
    [InlineData(-50)]
    [InlineData(20)]
    [InlineData(200)]
    public void TheRangeOfTheLinearModelGivesNoWarning(double celsius)
    {
        Assert.Null(ConductorTemperatureWarning.For(celsius));
    }

    [Theory]
    [InlineData(-51)]
    [InlineData(201)]
    public void OutsideTheRangeTheWarningNamesItWithTypographicMinus(double celsius)
    {
        Assert.Equal(
            "The temperature lies outside −50 °C to 200 °C, where the linear model of ρ holds. So the resistance is only an estimate.",
            ConductorTemperatureWarning.For(celsius));
    }
}

using System.Numerics;
using EeCalc.Core;

namespace EeCalc.Core.Tests;

/// <summary>
/// Inputs at the edge of the double range or of a formula, where a direct textbook formula loses its precision.
/// The expected values come from series expansions or limits worked by hand.
/// </summary>
public class EdgeCaseTests
{
    private static void AssertRelative(double expected, double actual, double tolerance)
    {
        Assert.True(Math.Abs(actual / expected - 1) <= tolerance, $"Expected {expected}, got {actual}.");
    }

    /// <summary>
    /// A dimmer at α = 179.9° conducts for θ = 0.1°. For small θ, 2θ − sin 2θ ≈ 4θ³/3. So U/Û ≈ √(θ³/(3π))
    /// and the rectified mean 2·sin²(θ/2)/π ≈ θ²/(2π). The textbook form (1 + cos α)/π cancels here.
    /// </summary>
    [Fact]
    public void ADimmerNearlyOffKeepsItsPrecision()
    {
        var waveform = new Waveform(WaveformShape.PhaseControlledSine, 179.9);

        AssertRelative(2.37509e-5, waveform.RmsFactor, 1e-4);
        AssertRelative(4.84813e-7, waveform.RectifiedMeanFactor, 1e-4);
    }

    /// <summary>
    /// The squares of 1e-200 A would underflow to zero. THD_F = 0.5 / 1 and I = I₁·√1.25 do not depend on the scale.
    /// </summary>
    [Fact]
    public void TinyCurrentsGiveTheSameDistortion()
    {
        var harmonics = new Harmonics(0, 1e-200, [new Harmonic(3, 0.5e-200)]);

        AssertRelative(0.5, harmonics.DistortionToFundamental, 1e-12);
        AssertRelative(1.118034e-200, harmonics.TotalRms, 1e-6);
    }

    /// <summary>
    /// Series RLC with R = 1 MΩ, L = 1 H, C = 1 F: α = R/(2L) = 5e5 1/s, ω₀ = 1 1/s, Q = 1e-6.
    /// The corners are ω₁,₂ = √(α² + ω₀²) ∓ α, so ω₁ ≈ ω₀²/(2α) = 1e-6 1/s and ω₂ ≈ 2α = 1e6 1/s.
    /// </summary>
    [Fact]
    public void AStronglyDampedCircuitHasBothCorners()
    {
        var resonance = new Resonance(NetworkTopology.Series, 1e6, 1, 1);

        AssertRelative(1e-6 / (2 * Math.PI), resonance.LowerCornerHz, 1e-6);
        AssertRelative(1e6 / (2 * Math.PI), resonance.UpperCornerHz, 1e-6);
    }

    /// <summary>
    /// Far above the corner, the gain is −20 dB per decade: −6000 dB at 1e300 times the corner, without overflow.
    /// </summary>
    [Fact]
    public void AFilterFarFromItsCornerHasAFiniteGain()
    {
        Assert.Equal(-6000, FirstOrderFilter.GainDb(FilterType.LowPass, 1e300, 1), 1e-6);
        Assert.Equal(-6000, FirstOrderFilter.GainDb(FilterType.HighPass, 1e-300, 1), 1e-6);
    }

    /// <summary>
    /// The crest of a dimmer at α = 179.9° is sin 0.1° = 1.745328e-3 of the sine peak.
    /// </summary>
    [Fact]
    public void ADimmerNearlyOffKeepsItsPeak()
    {
        AssertRelative(1.745328e-3, new Waveform(WaveformShape.PhaseControlledSine, 179.9).ControlledPeakFactor, 1e-6);
    }

    /// <summary>
    /// The coil branch of (R + L) ∥ C left empty leaves the capacitor alone: Z = 1/(jωC) = −j1 kΩ at ω = 1000 1/s, 1 µF.
    /// </summary>
    [Fact]
    public void AParallelCircuitWithOnlyTheCapacitorIsTheCapacitor()
    {
        var network = new AcNetwork(NetworkTopology.CoilParallelCapacitor, null, null, 1e-6);

        Complex impedance = network.ImpedanceAt(1000 / (2 * Math.PI));

        Assert.Equal(0, impedance.Real, 1e-9);
        Assert.Equal(-1000, impedance.Imaginary, 1e-9);
    }

    [Theory]
    [InlineData(double.Epsilon)]
    [InlineData(1e308)]
    public void AValueOutsideTheStandardRangeIsRejected(double value)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => StandardValue.Nearest(value, ESeries.E12));
    }

    /// <summary>
    /// L = 1 H, C = 1 F, so ζ = R/2. Critically damped, u_C/U = 1 − (1 + t)·e^(−t) reaches 98 % where
    /// (1 + t)·e^(−t) = 0.02, at t = 5.834 s. Slightly below and slightly above ζ = 1 the settling time must be the same.
    /// </summary>
    [Theory]
    [InlineData(1 - 1e-5)]
    [InlineData(1)]
    [InlineData(1 + 1e-5)]
    public void TheSettlingTimeIsContinuousAtCriticalDamping(double dampingRatio)
    {
        var response = new RlcStepResponse(2 * dampingRatio, 1, 1, 10);

        Assert.Equal(5.834, response.SettlingTimeSecond, 2e-3);
    }

    /// <summary>
    /// Star with neutral at 400 V: Z1 = 10 Ω takes (230.94 V)² / 10 Ω = 5333.3 W, the open phase L3 takes nothing.
    /// </summary>
    [Fact]
    public void AnOpenPhaseTakesNoPower()
    {
        var load = new UnbalancedLoad(400, [new Complex(10, 0), new Complex(10, 0), null], UnbalancedConnection.StarWithNeutral);

        Assert.Equal(5333.333, load.PhasePowers[0].Real, 1e-3);
        Assert.Equal(Complex.Zero, load.PhasePowers[2]);
    }
}

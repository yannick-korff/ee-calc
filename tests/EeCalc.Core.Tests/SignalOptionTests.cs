using EeCalc.Core;

namespace EeCalc.Core.Tests;

/// <summary>
/// Checks every option of the signal cards at the core level: all eight waveform shapes of the RMS and the Fourier
/// card with their duty cycle and firing angle, and the inputs of the harmonics card. It also covers the limits of
/// the parameters, the switch points of the formulas and the exceptions for invalid input.
/// </summary>
public class SignalOptionTests
{
    /// <summary>
    /// Worked by hand from the definitions on each shape. The pulse uses D = 0.25 and the dimmer α = 90°.
    /// The dimmer at 90° conducts half of each half wave, so U² = Û²/4 and |u|‾ = Û/π like the half-wave rectifier.
    /// </summary>
    [Theory]
    [InlineData(WaveformShape.Sine, 0.5, 0.70710678, 0.63661977, 0.0)]
    [InlineData(WaveformShape.FullWaveRectified, 0.5, 0.70710678, 0.63661977, 0.63661977)]
    [InlineData(WaveformShape.HalfWaveRectified, 0.5, 0.5, 0.31830989, 0.31830989)]
    [InlineData(WaveformShape.Square, 0.5, 1.0, 1.0, 0.0)]
    [InlineData(WaveformShape.Triangle, 0.5, 0.57735027, 0.5, 0.0)]
    [InlineData(WaveformShape.Sawtooth, 0.5, 0.57735027, 0.5, 0.0)]
    [InlineData(WaveformShape.Pulse, 0.25, 0.5, 0.25, 0.25)]
    [InlineData(WaveformShape.PhaseControlledSine, 90.0, 0.5, 0.31830989, 0.0)]
    public void EveryShapeHasItsRmsRectifiedMeanAndMean(WaveformShape shape, double parameter, double rms, double rectifiedMean, double mean)
    {
        var waveform = new Waveform(shape, parameter);

        Assert.Equal(rms, waveform.RmsFactor, 1e-8);
        Assert.Equal(rectifiedMean, waveform.RectifiedMeanFactor, 1e-8);
        Assert.Equal(mean, waveform.MeanFactor, 1e-8);
    }

    /// <summary>
    /// Worked by hand: U~ = √(U² − ū²). Full wave: √(1/2 − 4/π²) = 0.307758. Half wave: √(1/4 − 1/π²) = 0.385589.
    /// Pulse with D = 0.25: √(0.25 − 0.0625) = 0.433013. The symmetric shapes have no DC part, so U~ = U.
    /// </summary>
    [Theory]
    [InlineData(WaveformShape.Sine, 0.5, 0.70710678)]
    [InlineData(WaveformShape.FullWaveRectified, 0.5, 0.30775845)]
    [InlineData(WaveformShape.HalfWaveRectified, 0.5, 0.38558892)]
    [InlineData(WaveformShape.Square, 0.5, 1.0)]
    [InlineData(WaveformShape.Triangle, 0.5, 0.57735027)]
    [InlineData(WaveformShape.Sawtooth, 0.5, 0.57735027)]
    [InlineData(WaveformShape.Pulse, 0.25, 0.43301270)]
    [InlineData(WaveformShape.PhaseControlledSine, 90.0, 0.5)]
    public void TheAcPartLeavesOutTheMean(WaveformShape shape, double parameter, double acRms)
    {
        Assert.Equal(acRms, new Waveform(shape, parameter).AcRmsFactor, 1e-8);
    }

    [Theory]
    [InlineData(WaveformShape.Sine, 0.5, 2.0)]
    [InlineData(WaveformShape.FullWaveRectified, 0.5, 1.0)]
    [InlineData(WaveformShape.HalfWaveRectified, 0.5, 1.0)]
    [InlineData(WaveformShape.Square, 0.5, 2.0)]
    [InlineData(WaveformShape.Triangle, 0.5, 2.0)]
    [InlineData(WaveformShape.Sawtooth, 0.5, 2.0)]
    [InlineData(WaveformShape.Pulse, 0.25, 1.0)]
    [InlineData(WaveformShape.PhaseControlledSine, 60.0, 2.0)]
    public void EveryShapeHasItsPeakToPeakValue(WaveformShape shape, double parameter, double peakToPeak)
    {
        Assert.Equal(peakToPeak, new Waveform(shape, parameter).PeakToPeakFactor, 1e-12);
    }

    /// <summary>
    /// Pulse with D = 0.25: F = √D / D = 2 and C = 1/√D = 2. Dimmer at 90°: F = 0.5·π = π/2 and C = 1/0.5 = 2.
    /// </summary>
    [Theory]
    [InlineData(WaveformShape.Pulse, 0.25, 2.0, 2.0)]
    [InlineData(WaveformShape.PhaseControlledSine, 90.0, 1.57079633, 2.0)]
    public void TheParameterShapesHaveTheirFormAndCrestFactors(WaveformShape shape, double parameter, double formFactor, double crestFactor)
    {
        var waveform = new Waveform(shape, parameter);

        Assert.Equal(formFactor, waveform.FormFactor, 1e-8);
        Assert.Equal(crestFactor, waveform.CrestFactor, 1e-8);
    }

    [Theory]
    [InlineData(WaveformShape.Sine, 0.25, 1.0)]
    [InlineData(WaveformShape.Sine, 0.75, -1.0)]
    [InlineData(WaveformShape.FullWaveRectified, 0.75, 1.0)]
    [InlineData(WaveformShape.HalfWaveRectified, 0.25, 1.0)]
    [InlineData(WaveformShape.HalfWaveRectified, 0.75, 0.0)]
    [InlineData(WaveformShape.Square, 0.0, 1.0)]
    [InlineData(WaveformShape.Square, 0.49, 1.0)]
    [InlineData(WaveformShape.Square, 0.5, -1.0)]
    [InlineData(WaveformShape.Triangle, 0.125, 0.5)]
    [InlineData(WaveformShape.Triangle, 0.25, 1.0)]
    [InlineData(WaveformShape.Triangle, 0.5, 0.0)]
    [InlineData(WaveformShape.Triangle, 0.75, -1.0)]
    [InlineData(WaveformShape.Sawtooth, 0.0, -1.0)]
    [InlineData(WaveformShape.Sawtooth, 0.5, 0.0)]
    [InlineData(WaveformShape.Sawtooth, 0.75, 0.5)]
    public void TheShapesHaveTheirValuesOverThePeriod(WaveformShape shape, double fraction, double expected)
    {
        Assert.Equal(expected, new Waveform(shape).ValueAt(fraction), 1e-12);
    }

    [Theory]
    [InlineData(0.0, 1.0)]
    [InlineData(0.24, 1.0)]
    [InlineData(0.25, 0.0)]
    [InlineData(0.9, 0.0)]
    public void APulseIsHighForTheDutyCycle(double fraction, double expected)
    {
        Assert.Equal(expected, new Waveform(WaveformShape.Pulse, 0.25).ValueAt(fraction), 1e-12);
    }

    /// <summary>
    /// At α = 90° the dimmer blocks the first half of each half wave. 0.3 T is 108°, so u = sin 108° = 0.951057,
    /// and 0.8 T is 288°, so u = −0.951057.
    /// </summary>
    [Theory]
    [InlineData(0.2, 0.0)]
    [InlineData(0.3, 0.95105652)]
    [InlineData(0.7, 0.0)]
    [InlineData(0.8, -0.95105652)]
    public void TheDimmerConductsOnlyAfterTheFiringAngle(double fraction, double expected)
    {
        Assert.Equal(expected, new Waveform(WaveformShape.PhaseControlledSine, 90).ValueAt(fraction), 1e-8);
    }

    [Theory]
    [InlineData(WaveformShape.Triangle)]
    [InlineData(WaveformShape.Sawtooth)]
    [InlineData(WaveformShape.HalfWaveRectified)]
    public void TheValueRepeatsEveryPeriod(WaveformShape shape)
    {
        var waveform = new Waveform(shape);

        Assert.Equal(waveform.ValueAt(0.3), waveform.ValueAt(1.3), 1e-12);
        Assert.Equal(waveform.ValueAt(0.3), waveform.ValueAt(-0.7), 1e-12);
    }

    [Theory]
    [InlineData(0.0)]
    [InlineData(-0.1)]
    [InlineData(1.01)]
    [InlineData(double.NaN)]
    public void APulseRejectsADutyCycleOutsideZeroToOne(double dutyCycle)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new Waveform(WaveformShape.Pulse, dutyCycle));
    }

    [Theory]
    [InlineData(-0.1)]
    [InlineData(180.0)]
    [InlineData(200.0)]
    [InlineData(double.NaN)]
    public void TheDimmerRejectsAFiringAngleOutsideZeroTo180Degrees(double firingAngle)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new Waveform(WaveformShape.PhaseControlledSine, firingAngle));
    }

    [Theory]
    [InlineData(WaveformShape.Sine)]
    [InlineData(WaveformShape.Square)]
    [InlineData(WaveformShape.Triangle)]
    public void TheOtherShapesIgnoreTheParameter(WaveformShape shape)
    {
        var plain = new Waveform(shape);
        var withParameter = new Waveform(shape, 1000);

        Assert.Equal(plain.RmsFactor, withParameter.RmsFactor, 1e-15);
        Assert.Equal(plain.ValueAt(0.1), withParameter.ValueAt(0.1), 1e-15);
    }

    /// <summary>
    /// D = 1 is a constant Û: U = ū = Û, no AC part, F = C = 1 and no fundamental.
    /// </summary>
    [Fact]
    public void APulseWithFullDutyCycleIsDirectCurrent()
    {
        var pulse = new Waveform(WaveformShape.Pulse, 1);

        Assert.Equal(1, pulse.RmsFactor, 1e-15);
        Assert.Equal(1, pulse.MeanFactor, 1e-15);
        Assert.Equal(0, pulse.AcRmsFactor, 1e-15);
        Assert.Equal(1, pulse.FormFactor, 1e-15);
        Assert.Equal(1, pulse.CrestFactor, 1e-15);
        Assert.Null(FourierSeries.TotalHarmonicDistortion(pulse));
    }

    /// <summary>
    /// D = 1e-12: U = √D·Û = 1e-6·Û and C = 1/√D = 1e6.
    /// </summary>
    [Fact]
    public void AVeryShortPulseHasAHugeCrestFactor()
    {
        var pulse = new Waveform(WaveformShape.Pulse, 1e-12);

        Assert.Equal(1e-6, pulse.RmsFactor, 1e-15);
        Assert.Equal(1e6, pulse.CrestFactor, 1e-3);
    }

    /// <summary>
    /// α = 0 is the full sine: U = Û/√2, |u|‾ = 2Û/π, peak to peak 2Û and no distortion.
    /// </summary>
    [Fact]
    public void TheDimmerAtZeroDegreesIsASine()
    {
        var dimmer = new Waveform(WaveformShape.PhaseControlledSine, 0);
        var sine = new Waveform(WaveformShape.Sine);

        Assert.Equal(sine.RmsFactor, dimmer.RmsFactor, 1e-12);
        Assert.Equal(sine.RectifiedMeanFactor, dimmer.RectifiedMeanFactor, 1e-12);
        Assert.Equal(sine.CrestFactor, dimmer.CrestFactor, 1e-12);
        Assert.Equal(2, dimmer.PeakToPeakFactor, 1e-12);
        Assert.Equal(0, FourierSeries.TotalHarmonicDistortion(dimmer)!.Value, 1e-6);
    }

    /// <summary>
    /// Worked by hand at α = 135°: the conduction angle c = π/4 gives U² = (2c − sin 2c)/(4π) = (π/2 − 1)/(4π),
    /// so U = 0.213126·Û. The highest value is sin 135° = 0.707107, so C = 0.707107/0.213126 = 3.31779 and
    /// U_pp = 1.414214·Û. |u|‾ = (1 + cos 135°)/π = 0.093231·Û.
    /// </summary>
    [Fact]
    public void TheDimmerAbove90DegreesCutsTheCrestOff()
    {
        var dimmer = new Waveform(WaveformShape.PhaseControlledSine, 135);

        Assert.Equal(0.21312562, dimmer.RmsFactor, 1e-8);
        Assert.Equal(Math.Sqrt(0.5), dimmer.ControlledPeakFactor, 1e-12);
        Assert.Equal(3.31779348, dimmer.CrestFactor, 1e-7);
        Assert.Equal(Math.Sqrt(2), dimmer.PeakToPeakFactor, 1e-12);
        Assert.Equal(0.09323081, dimmer.RectifiedMeanFactor, 1e-8);
    }

    /// <summary>
    /// At 90° both cases of the highest value give 1, because sin 90° = 1. So the crest factor has no jump there.
    /// </summary>
    [Fact]
    public void TheCrestFactorIsContinuousAt90Degrees()
    {
        double below = new Waveform(WaveformShape.PhaseControlledSine, 90 - 1e-9).CrestFactor;
        double at = new Waveform(WaveformShape.PhaseControlledSine, 90).CrestFactor;
        double above = new Waveform(WaveformShape.PhaseControlledSine, 90 + 1e-9).CrestFactor;

        Assert.Equal(at, below, 1e-7);
        Assert.Equal(at, above, 1e-7);
    }

    /// <summary>
    /// Near α = 180° the conduction angle c is tiny. Worked by hand from the series x − sin x = x³/6 for x = 2c:
    /// U² = (2c)³/(24π) = c³/(3π) and |u|‾ = 2·sin²(c/2)/π = c²/(2π). At α = 179.9999° c = 1.745329e-6 rad,
    /// so U = 7.5108e-10·Û, where the form 1 − α/π + sin 2α/(2π) would cancel to noise.
    /// </summary>
    [Fact]
    public void TheDimmerNear180DegreesKeepsItsDigits()
    {
        var dimmer = new Waveform(WaveformShape.PhaseControlledSine, 179.9999);
        double conduction = Phasor.ToRadian(180 - 179.9999);
        double rms = Math.Sqrt(conduction * conduction * conduction / (3 * Math.PI));
        double rectifiedMean = conduction * conduction / (2 * Math.PI);

        Assert.Equal(rms, dimmer.RmsFactor, rms * 1e-6);
        Assert.Equal(rectifiedMean, dimmer.RectifiedMeanFactor, rectifiedMean * 1e-6);
        Assert.Equal(Math.Sin(conduction), dimmer.ControlledPeakFactor, conduction * 1e-6);
    }

    /// <summary>
    /// The RMS value switches from x − sin x to its series at x = 2c = 0.01, that is c = 0.005 rad = 0.2864789°.
    /// Both sides of the switch point agree within 1e-6 of the value, so the switch causes no visible jump.
    /// </summary>
    [Fact]
    public void TheDimmerRmsHasNoJumpAtTheSeriesSwitch()
    {
        double switchAngle = 180 - Phasor.ToDegree(0.005);
        double below = new Waveform(WaveformShape.PhaseControlledSine, switchAngle - 1e-9).RmsFactor;
        double above = new Waveform(WaveformShape.PhaseControlledSine, switchAngle + 1e-9).RmsFactor;

        Assert.Equal(below, above, below * 1e-6);
    }

    [Fact]
    public void TheSeriesNeedsAtLeastTheFundamental()
    {
        var sine = new Waveform(WaveformShape.Sine);

        Assert.Throws<ArgumentOutOfRangeException>(() => FourierSeries.Terms(sine, 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => FourierSeries.Terms(sine, -1));
    }

    [Fact]
    public void TheSeriesListsTheOrdersFromOneToN()
    {
        IReadOnlyList<FourierTerm> terms = FourierSeries.Terms(new Waveform(WaveformShape.Square), 5);

        Assert.Equal(new[] { 1, 2, 3, 4, 5 }, terms.Select(term => term.Order));
    }

    [Fact]
    public void ASineHasOnlyTheFundamental()
    {
        var sine = new Waveform(WaveformShape.Sine);

        Assert.Equal(1, FourierSeries.Term(sine, 1).SineFactor, 1e-15);
        Assert.Equal(0, FourierSeries.Term(sine, 2).AmplitudeFactor, 1e-15);
        Assert.Equal(0, FourierSeries.Term(sine, 3).AmplitudeFactor, 1e-15);
        Assert.Equal(0, FourierSeries.TotalHarmonicDistortion(sine)!.Value, 1e-12);
    }

    /// <summary>
    /// Worked by hand for D = 0.25: a₁ = sin(π/2)/π = 1/π and b₁ = (1 − cos(π/2))/π = 1/π, so Û₁ = √2/π = 0.450158·Û
    /// with the sine phase atan2(a₁, b₁) = 45°. The fourth harmonic vanishes, because sin(πnD) = sin π = 0.
    /// </summary>
    [Fact]
    public void APulseHasTheHarmonicsOfItsDutyCycle()
    {
        var pulse = new Waveform(WaveformShape.Pulse, 0.25);
        FourierTerm fundamental = FourierSeries.Term(pulse, 1);

        Assert.Equal(1 / Math.PI, fundamental.CosineFactor, 1e-12);
        Assert.Equal(1 / Math.PI, fundamental.SineFactor, 1e-12);
        Assert.Equal(Math.Sqrt(2) / Math.PI, fundamental.AmplitudeFactor, 1e-12);
        Assert.Equal(45, fundamental.SinePhaseDegree, 1e-10);
        Assert.Equal(0, FourierSeries.Term(pulse, 4).AmplitudeFactor, 1e-12);
    }

    /// <summary>
    /// Worked by hand: a pulse with D = 0.5 is (square + 1)/2, so it has half the harmonics of the square wave
    /// and the same THD of 48.34 %. With D = 0.25: U~² = D(1 − D) = 0.1875 and U₁² = 1/π² = 0.101321,
    /// so THD = √(0.1875 − 0.101321)/0.318310 = 92.23 %.
    /// </summary>
    [Theory]
    [InlineData(0.5, 0.483426)]
    [InlineData(0.25, 0.922253)]
    public void ThePulseDistortionDependsOnTheDutyCycle(double dutyCycle, double distortion)
    {
        Assert.Equal(distortion, FourierSeries.TotalHarmonicDistortion(new Waveform(WaveformShape.Pulse, dutyCycle))!.Value, 1e-6);
    }

    /// <summary>
    /// The phase φ_n of Ĉ_n·sin(nωt + φ_n). The square wave is a pure sine series, so φ = 0°. The sawtooth and the
    /// third harmonic of the triangle have negative sine factors, so φ = 180°. The second harmonic of the half-wave
    /// rectifier is −cos 2ωt, so φ = −90°. The dimmer at 90° has a₁ = −1/π and b₁ = 0.5, so φ₁ = atan2(−0.3183, 0.5) = −32.48°.
    /// </summary>
    [Theory]
    [InlineData(WaveformShape.Square, 0.5, 1, 0.0)]
    [InlineData(WaveformShape.Sawtooth, 0.5, 1, 180.0)]
    [InlineData(WaveformShape.Triangle, 0.5, 3, 180.0)]
    [InlineData(WaveformShape.HalfWaveRectified, 0.5, 2, -90.0)]
    [InlineData(WaveformShape.PhaseControlledSine, 90.0, 1, -32.4816366)]
    public void TheHarmonicsHaveTheirSinePhase(WaveformShape shape, double parameter, int order, double phaseDegree)
    {
        Assert.Equal(phaseDegree, FourierSeries.Term(new Waveform(shape, parameter), order).SinePhaseDegree, 1e-6);
    }

    /// <summary>
    /// The dimmer has half-wave symmetry, u(t + T/2) = −u(t), so all even harmonics vanish.
    /// </summary>
    [Theory]
    [InlineData(2)]
    [InlineData(4)]
    [InlineData(10)]
    public void TheDimmerHasNoEvenHarmonics(int order)
    {
        Assert.Equal(0, FourierSeries.Term(new Waveform(WaveformShape.PhaseControlledSine, 45), order).AmplitudeFactor, 1e-12);
    }

    /// <summary>
    /// Worked by hand: 0.3·cos(nωt) + 0.4·sin(nωt) has the peak √(0.09 + 0.16) = 0.5, the RMS value 0.5/√2
    /// and the sine phase atan2(0.3, 0.4) = 36.87°. At t = 0 it is 0.3, and a quarter period of the fundamental
    /// later the first harmonic is 0.4.
    /// </summary>
    [Fact]
    public void ATermCombinesItsCosineAndSineParts()
    {
        var term = new FourierTerm(1, 0.3, 0.4);

        Assert.Equal(0.5, term.AmplitudeFactor, 1e-15);
        Assert.Equal(0.5 / Math.Sqrt(2), term.RmsFactor, 1e-15);
        Assert.Equal(36.8698976, term.SinePhaseDegree, 1e-6);
        Assert.Equal(0.3, term.ValueAt(0), 1e-15);
        Assert.Equal(0.4, term.ValueAt(0.25), 1e-15);
    }

    [Fact]
    public void WithoutHarmonicsTheDistortionIsZero()
    {
        var harmonics = new Harmonics(0, 10, []);

        Assert.Equal(0, harmonics.DistortionToFundamental);
        Assert.Equal(0, harmonics.DistortionToRms);
        Assert.Equal(10, harmonics.TotalRms, 1e-12);
        Assert.Equal(0, harmonics.HarmonicRms);
        Assert.Equal(1, harmonics.FundamentalShare, 1e-15);
    }

    /// <summary>
    /// Worked by hand: I₀ = ±3 A and I₁ = 4 A give I = 5 A and I₁/I = 0.8. The DC part raises the RMS value
    /// but is no harmonic, so THD_F stays 0.
    /// </summary>
    [Theory]
    [InlineData(3.0)]
    [InlineData(-3.0)]
    public void TheDcPartCountsInTheRmsValueButNotInTheDistortion(double dcValue)
    {
        var harmonics = new Harmonics(dcValue, 4, []);

        Assert.Equal(5, harmonics.TotalRms, 1e-12);
        Assert.Equal(0.8, harmonics.FundamentalShare, 1e-12);
        Assert.Equal(0, harmonics.DistortionToFundamental);
        Assert.Equal(0.8 * 0.9, harmonics.PowerFactor(0.9), 1e-12);
    }

    [Fact]
    public void AHarmonicOfZeroIsAllowed()
    {
        var harmonics = new Harmonics(0, 10, [new Harmonic(3, 0)]);

        Assert.Equal(0, harmonics.DistortionToFundamental);
        Assert.Equal(10, harmonics.TotalRms, 1e-12);
    }

    /// <summary>
    /// The core does not reject repeated orders. It adds them as squares like different orders: √(3² + 4²) = 5.
    /// The card rejects them before.
    /// </summary>
    [Fact]
    public void RepeatedOrdersAddAsSquares()
    {
        var harmonics = new Harmonics(0, 10, [new Harmonic(3, 3), new Harmonic(3, 4)]);

        Assert.Equal(5, harmonics.HarmonicRms, 1e-12);
    }

    /// <summary>
    /// The sums use ratios. So 1e-200 A squared, which would underflow to 0, still gives THD_F = 100 %,
    /// and 1e300 A squared, which would overflow, still gives I = √2·1e300 A.
    /// </summary>
    [Theory]
    [InlineData(1e-200)]
    [InlineData(1e300)]
    public void VerySmallAndVeryLargeCurrentsKeepTheirRatios(double current)
    {
        var harmonics = new Harmonics(0, current, [new Harmonic(3, current)]);

        Assert.Equal(1, harmonics.DistortionToFundamental, 1e-12);
        Assert.Equal(Math.Sqrt(0.5), harmonics.DistortionToRms, 1e-12);
        Assert.Equal(Math.Sqrt(2) * current, harmonics.TotalRms, Math.Sqrt(2) * current * 1e-12);
    }

    /// <summary>
    /// 1.5e308 A in the fundamental and in a harmonic give I = 2.1e308 A, above the largest double of 1.8e308.
    /// </summary>
    [Fact]
    public void AnRmsValueBeyondTheDoubleRangeIsRejected()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new Harmonics(0, 1.5e308, [new Harmonic(3, 1.5e308)]));
    }

    [Theory]
    [InlineData(0.0)]
    [InlineData(-1.0)]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    public void TheFundamentalMustBePositive(double fundamental)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new Harmonics(0, fundamental, []));
    }

    [Theory]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    [InlineData(double.NegativeInfinity)]
    public void TheDcPartMustBeFinite(double dcValue)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new Harmonics(dcValue, 1, []));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(0)]
    [InlineData(-3)]
    public void AHarmonicHasAnOrderOfAtLeastTwo(int order)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new Harmonics(0, 1, [new Harmonic(order, 0.1)]));
    }

    [Theory]
    [InlineData(-0.1)]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    public void AHarmonicMustNotBeNegative(double rms)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new Harmonics(0, 1, [new Harmonic(3, rms)]));
    }

    [Theory]
    [InlineData(1e-9)]
    [InlineData(1.0)]
    public void ThePowerFactorAcceptsADisplacementFactorUpToOne(double displacementFactor)
    {
        var harmonics = new Harmonics(0, 10, [new Harmonic(3, 3), new Harmonic(5, 4)]);

        Assert.Equal(10 / Math.Sqrt(125) * displacementFactor, harmonics.PowerFactor(displacementFactor), 1e-12);
    }

    [Theory]
    [InlineData(-0.5)]
    [InlineData(1.0000001)]
    [InlineData(double.NaN)]
    public void ThePowerFactorRejectsADisplacementFactorOutsideZeroToOne(double displacementFactor)
    {
        var harmonics = new Harmonics(0, 10, []);

        Assert.Throws<ArgumentOutOfRangeException>(() => harmonics.PowerFactor(displacementFactor));
    }

    /// <summary>
    /// cos φ₁ = 0 is a purely reactive fundamental, for example a choke. So λ = (I₁/I)·0 = 0, as the card shows it.
    /// </summary>
    [Fact]
    public void APurelyReactiveFundamentalHasAPowerFactorOfZero()
    {
        var harmonics = new Harmonics(0, 10, [new Harmonic(3, 3)]);

        Assert.Equal(0, harmonics.PowerFactor(0));
    }

    /// <summary>
    /// Worked by hand: D = U·√(I₀² + ΣI_n²). 230 V with 3, 1.5, 0.8 and 0.4 A on I₁ = 10 A gives
    /// 230 V · √12.05 A = 798.402 var. A DC part of 5 A alone gives 230 V · 5 A = 1150 var.
    /// </summary>
    [Theory]
    [InlineData(0.0, 798.40152806)]
    [InlineData(5.0, 1150.0)]
    public void TheDistortionPowerCountsTheHarmonicsAndTheDcPart(double dcValue, double expected)
    {
        Harmonic[] items = dcValue == 0 ? [new Harmonic(3, 3), new Harmonic(5, 1.5), new Harmonic(7, 0.8), new Harmonic(9, 0.4)] : [];
        var harmonics = new Harmonics(dcValue, 10, items);

        Assert.Equal(expected, harmonics.DistortionPower(230), expected * 1e-9);
    }

    /// <summary>
    /// Worked by hand: I₁ = 1e-170 A with 30, 15, 8 and 4 % gives THD_F = √0.1205 = 0.347131 and
    /// D = 230 V · 1e-170 A · 0.347131 = 7.98402e-169 var. Squaring the currents gives about 1e-341, which underflows to 0.
    /// </summary>
    [Fact]
    public void TheDistortionPowerOfTinyCurrentsDoesNotUnderflow()
    {
        const double fundamental = 1e-170;
        var harmonics = new Harmonics(0, fundamental,
            [new Harmonic(3, 0.3 * fundamental), new Harmonic(5, 0.15 * fundamental), new Harmonic(7, 0.08 * fundamental), new Harmonic(9, 0.04 * fundamental)]);

        Assert.Equal(7.98401528e-169, harmonics.DistortionPower(230), 7.98401528e-169 * 1e-8);
    }

    [Theory]
    [InlineData(0.0)]
    [InlineData(-230.0)]
    [InlineData(double.NaN)]
    public void TheDistortionPowerNeedsAPositiveVoltage(double voltage)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new Harmonics(0, 10, []).DistortionPower(voltage));
    }

    /// <summary>
    /// IEEE 519, TDD worked by hand: √ΣI_n² / I_L = √12.05 A / 20 A = 3.47131 A / 20 A = 17.3566 %.
    /// With I_L = I₁ the TDD equals THD_F.
    /// </summary>
    [Fact]
    public void TheTddRelatesTheHarmonicsToTheDemandCurrent()
    {
        var harmonics = new Harmonics(0, 10, [new Harmonic(3, 3), new Harmonic(5, 1.5), new Harmonic(7, 0.8), new Harmonic(9, 0.4)]);

        Assert.Equal(0.173565550, harmonics.DistortionToDemandCurrent(20), 1e-9);
        Assert.Equal(harmonics.DistortionToFundamental, harmonics.DistortionToDemandCurrent(10), 1e-15);
        Assert.Throws<ArgumentOutOfRangeException>(() => harmonics.DistortionToDemandCurrent(0));
    }

    /// <summary>
    /// Worked by hand: 1/T·∫|u − ū| dt = 2/T·∫(u − ū) dt over u > ū. The area of sin θ above the level m on one half
    /// wave is 2·cos θ₀ − m·(π − 2θ₀) with θ₀ = arcsin m.
    /// |sin| with m = 2/π: θ₀ = 0.690107, area 1.542357 − 1.121331 = 0.421026, times 2/π gives 0.268034.
    /// Half wave with m = 1/π: θ₀ = 0.323946, area 1.895975 − 0.793766 = 1.102209, over π gives 0.350842.
    /// Pulse with D = 0.25: 2D(1 − D) = 0.375. The symmetric shapes have ū = 0, so the value is the rectified mean.
    /// </summary>
    [Theory]
    [InlineData(WaveformShape.Sine, 0.5, 0.63661977)]
    [InlineData(WaveformShape.FullWaveRectified, 0.5, 0.26803432)]
    [InlineData(WaveformShape.HalfWaveRectified, 0.5, 0.35084241)]
    [InlineData(WaveformShape.Square, 0.5, 1.0)]
    [InlineData(WaveformShape.Triangle, 0.5, 0.5)]
    [InlineData(WaveformShape.Sawtooth, 0.5, 0.5)]
    [InlineData(WaveformShape.Pulse, 0.25, 0.375)]
    [InlineData(WaveformShape.Pulse, 1.0, 0.0)]
    [InlineData(WaveformShape.PhaseControlledSine, 90.0, 0.31830989)]
    public void TheAcPartHasItsOwnRectifiedMean(WaveformShape shape, double parameter, double expected)
    {
        Assert.Equal(expected, new Waveform(shape, parameter).AcRectifiedMeanFactor, 1e-8);
    }

    /// <summary>
    /// The closed forms of the AC rectified mean agree with a numeric mean of |u − ū| over 200000 points.
    /// </summary>
    [Theory]
    [InlineData(WaveformShape.FullWaveRectified, 0.5)]
    [InlineData(WaveformShape.HalfWaveRectified, 0.5)]
    [InlineData(WaveformShape.Pulse, 0.3)]
    public void TheAcRectifiedMeanAgreesWithANumericIntegration(WaveformShape shape, double parameter)
    {
        var waveform = new Waveform(shape, parameter);
        const int samples = 200_000;
        double sum = 0;

        for (int index = 0; index < samples; index++)
        {
            sum += Math.Abs(waveform.ValueAt((index + 0.5) / samples) - waveform.MeanFactor);
        }

        Assert.Equal(sum / samples, waveform.AcRectifiedMeanFactor, 1e-5);
    }

    /// <summary>
    /// The pulse and the dimmer have no sensible default for D or α, so the constructor without parameter rejects them.
    /// </summary>
    [Theory]
    [InlineData(WaveformShape.Pulse)]
    [InlineData(WaveformShape.PhaseControlledSine)]
    public void TheParameterShapesNeedTheirParameter(WaveformShape shape)
    {
        Assert.Throws<ArgumentException>(() => new Waveform(shape));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void ATermNeedsAnOrderOfAtLeastOne(int order)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => FourierSeries.Term(new Waveform(WaveformShape.Sawtooth), order));
    }

    /// <summary>
    /// IEC 61000-2-2 sums the THD up to H = 40 and IEEE 519 up to H = 50. Worked by hand for the square wave with
    /// U_n/U₁ = 1/n for odd n: √(1/3² + 1/5² + … + 1/39²) = 0.470322 and up to 1/49² it is 0.472971.
    /// The sawtooth has U_n/U₁ = 1/n for all n: √(1/2² + … + 1/40²) = 0.787556. All orders give 0.483426 and 0.803078.
    /// </summary>
    [Theory]
    [InlineData(WaveformShape.Square, 40, 0.4703224)]
    [InlineData(WaveformShape.Square, 50, 0.4729713)]
    [InlineData(WaveformShape.Sawtooth, 40, 0.7875557)]
    public void TheThdCanStopAtTheOrderOfAStandard(WaveformShape shape, int highestOrder, double expected)
    {
        var waveform = new Waveform(shape);

        Assert.Equal(expected, FourierSeries.TotalHarmonicDistortion(waveform, highestOrder)!.Value, 1e-7);
        Assert.True(FourierSeries.TotalHarmonicDistortion(waveform, highestOrder) < FourierSeries.TotalHarmonicDistortion(waveform));
    }

    /// <summary>
    /// Up to the order 2 the THD of the half-wave rectified sine is U₂/U₁ = (2/(3π))/(1/2) = 4/(3π) = 0.424413.
    /// |sin| has no fundamental, and a sine has no harmonics.
    /// </summary>
    [Fact]
    public void TheThdUpToAnOrderAddsTheListedHarmonics()
    {
        Assert.Equal(4 / (3 * Math.PI), FourierSeries.TotalHarmonicDistortion(new Waveform(WaveformShape.HalfWaveRectified), 2)!.Value, 1e-12);
        Assert.Null(FourierSeries.TotalHarmonicDistortion(new Waveform(WaveformShape.FullWaveRectified), 40));
        Assert.Equal(0, FourierSeries.TotalHarmonicDistortion(new Waveform(WaveformShape.Sine), 50)!.Value, 1e-15);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(0)]
    public void TheThdNeedsAtLeastTheSecondOrder(int highestOrder)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => FourierSeries.TotalHarmonicDistortion(new Waveform(WaveformShape.Square), highestOrder));
    }
}

using EeCalc.Core;

namespace EeCalc.Core.Tests;

public class SignalTests
{
    /// <summary>
    /// The form and crest factors of the usual tables (for example Hagmann, Grundlagen der Elektrotechnik,
    /// or the Europa Tabellenbuch Elektrotechnik).
    /// </summary>
    [Theory]
    [InlineData(WaveformShape.Sine, 1.1107, 1.4142)]
    [InlineData(WaveformShape.FullWaveRectified, 1.1107, 1.4142)]
    [InlineData(WaveformShape.HalfWaveRectified, 1.5708, 2.0)]
    [InlineData(WaveformShape.Square, 1.0, 1.0)]
    [InlineData(WaveformShape.Triangle, 1.1547, 1.7321)]
    [InlineData(WaveformShape.Sawtooth, 1.1547, 1.7321)]
    public void TheFactorsMatchTheTables(WaveformShape shape, double formFactor, double crestFactor)
    {
        var waveform = new Waveform(shape);

        Assert.Equal(formFactor, waveform.FormFactor, 1e-4);
        Assert.Equal(crestFactor, waveform.CrestFactor, 1e-4);
    }

    [Theory]
    [InlineData(WaveformShape.Sine)]
    [InlineData(WaveformShape.HalfWaveRectified)]
    [InlineData(WaveformShape.Triangle)]
    [InlineData(WaveformShape.Sawtooth)]
    [InlineData(WaveformShape.PhaseControlledSine, 60.0)]
    [InlineData(WaveformShape.Pulse, 0.3)]
    public void TheClosedFormsAgreeWithANumericIntegration(WaveformShape shape, double parameter = 0.5)
    {
        var waveform = new Waveform(shape, parameter);
        const int samples = 200_000;
        double squares = 0;
        double magnitudes = 0;
        double sum = 0;

        for (int index = 0; index < samples; index++)
        {
            double value = waveform.ValueAt((index + 0.5) / samples);
            squares += value * value;
            magnitudes += Math.Abs(value);
            sum += value;
        }

        Assert.Equal(Math.Sqrt(squares / samples), waveform.RmsFactor, 1e-5);
        Assert.Equal(magnitudes / samples, waveform.RectifiedMeanFactor, 1e-5);
        Assert.Equal(sum / samples, waveform.MeanFactor, 1e-5);
    }

    [Fact]
    public void ADimmerAtNinetyDegreesHalvesThePower()
    {
        var waveform = new Waveform(WaveformShape.PhaseControlledSine, 90);

        Assert.Equal(0.5, waveform.RmsFactor * waveform.RmsFactor / 0.5, 1e-12);
    }

    /// <summary>
    /// Bronstein, Semendjajew, Taschenbuch der Mathematik, table of Fourier expansions:
    /// the square wave is 4/π·(sin x + sin 3x / 3 + sin 5x / 5 + …).
    /// </summary>
    [Fact]
    public void TheSquareWaveHasTheOddHarmonicsFourOverNPi()
    {
        var square = new Waveform(WaveformShape.Square);

        Assert.Equal(4 / Math.PI, FourierSeries.Term(square, 1).AmplitudeFactor, 1e-12);
        Assert.Equal(0, FourierSeries.Term(square, 2).AmplitudeFactor, 1e-12);
        Assert.Equal(4 / (3 * Math.PI), FourierSeries.Term(square, 3).AmplitudeFactor, 1e-12);
    }

    /// <summary>
    /// Worked by hand from THD = √(U² − U₁²) / U₁ and the series above.
    /// The total harmonic distortion of the textbook waveforms: √(π²/8 − 1) = 48.3 % for the square wave,
    /// √(π⁴/96 − 1) = 12.1 % for the triangle and √(π²/6 − 1) = 80.3 % for the sawtooth.
    /// </summary>
    [Theory]
    [InlineData(WaveformShape.Square, 0.48343)]
    [InlineData(WaveformShape.Triangle, 0.12115)]
    [InlineData(WaveformShape.Sawtooth, 0.80308)]
    public void TheDistortionOfTheTextbookWaveformsIsKnown(WaveformShape shape, double expected)
    {
        Assert.Equal(expected, FourierSeries.TotalHarmonicDistortion(new Waveform(shape))!.Value, 1e-5);
    }

    [Fact]
    public void AFullWaveRectifiedSineHasNoFundamental()
    {
        var rectified = new Waveform(WaveformShape.FullWaveRectified);

        Assert.Null(FourierSeries.TotalHarmonicDistortion(rectified));
        Assert.Equal(4 / (3 * Math.PI), FourierSeries.Term(rectified, 2).AmplitudeFactor, 1e-12);
    }

    [Fact]
    public void ThePartialSumApproachesTheWaveform()
    {
        var triangle = new Waveform(WaveformShape.Triangle);
        IReadOnlyList<FourierTerm> terms = FourierSeries.Terms(triangle, 999);

        foreach (double fraction in new[] { 0.1, 0.25, 0.6, 0.9 })
        {
            Assert.Equal(triangle.ValueAt(fraction), FourierSeries.PartialSumAt(triangle, terms, fraction), 2e-3);
        }
    }

    [Fact]
    public void TheNumericDimmerCoefficientsMatchTheClosedForm()
    {
        // At α = 90°: b₁ = (π − α + sin 2α / 2)/π = 0.5 and a₁ = −sin²α / π = −1/π.
        FourierTerm fundamental = FourierSeries.Term(new Waveform(WaveformShape.PhaseControlledSine, 90), 1);

        Assert.Equal(0.5, fundamental.SineFactor, 1e-10);
        Assert.Equal(-1 / Math.PI, fundamental.CosineFactor, 1e-10);
    }

    [Fact]
    public void HarmonicsAddAsSquares()
    {
        // I₁ = 10 A, I₃ = 3 A, I₅ = 4 A: the harmonics have 5 A, I = √125 = 11.18 A,
        // THD_F = 50 %, THD_R = 44.7 %, λ = 10/11.18 = 0.894 with cos φ₁ = 1.
        var harmonics = new Harmonics(0, 10, [new Harmonic(3, 3), new Harmonic(5, 4)]);

        Assert.Equal(Math.Sqrt(125), harmonics.TotalRms, 1e-12);
        Assert.Equal(0.5, harmonics.DistortionToFundamental, 1e-12);
        Assert.Equal(5 / Math.Sqrt(125), harmonics.DistortionToRms, 1e-12);
        Assert.Equal(10 / Math.Sqrt(125), harmonics.PowerFactor(1), 1e-12);
    }

    /// <summary>
    /// Bronstein, Semendjajew, Taschenbuch der Mathematik, table of Fourier expansions:
    /// |sin x| = 2/π − 4/π·(cos 2x / (1·3) + cos 4x / (3·5) + cos 6x / (5·7) + …).
    /// </summary>
    [Fact]
    public void TheFullWaveRectifiedSineMatchesTheTable()
    {
        var rectified = new Waveform(WaveformShape.FullWaveRectified);

        Assert.Equal(2 / Math.PI, rectified.MeanFactor, 1e-12);
        Assert.Equal(-4 / (3 * Math.PI), FourierSeries.Term(rectified, 2).CosineFactor, 1e-12);
        Assert.Equal(-4 / (15 * Math.PI), FourierSeries.Term(rectified, 4).CosineFactor, 1e-12);
        Assert.Equal(-4 / (35 * Math.PI), FourierSeries.Term(rectified, 6).CosineFactor, 1e-12);
        Assert.Equal(0, FourierSeries.Term(rectified, 3).AmplitudeFactor, 1e-12);
    }

    /// <summary>
    /// Bronstein, Semendjajew, Taschenbuch der Mathematik, table of Fourier expansions: the half-wave rectified sine is
    /// 1/π + sin x / 2 − 2/π·(cos 2x / (1·3) + cos 4x / (3·5) + …).
    /// </summary>
    [Fact]
    public void TheHalfWaveRectifiedSineMatchesTheTable()
    {
        var rectified = new Waveform(WaveformShape.HalfWaveRectified);

        Assert.Equal(1 / Math.PI, rectified.MeanFactor, 1e-12);
        Assert.Equal(0.5, FourierSeries.Term(rectified, 1).SineFactor, 1e-12);
        Assert.Equal(0, FourierSeries.Term(rectified, 1).CosineFactor, 1e-12);
        Assert.Equal(-2 / (3 * Math.PI), FourierSeries.Term(rectified, 2).CosineFactor, 1e-12);
        Assert.Equal(-2 / (15 * Math.PI), FourierSeries.Term(rectified, 4).CosineFactor, 1e-12);
        Assert.Equal(0, FourierSeries.Term(rectified, 3).AmplitudeFactor, 1e-12);
        Assert.Equal(0, FourierSeries.Term(rectified, 5).AmplitudeFactor, 1e-12);
    }

    /// <summary>
    /// Bronstein, Semendjajew, Taschenbuch der Mathematik, table of Fourier expansions: the triangle that rises from 0 is
    /// 8/π²·(sin x − sin 3x / 9 + sin 5x / 25 − …), so the signs alternate.
    /// </summary>
    [Fact]
    public void TheTriangleHasAlternatingOddHarmonicsOverNSquared()
    {
        var triangle = new Waveform(WaveformShape.Triangle);
        double scale = 8 / (Math.PI * Math.PI);

        Assert.Equal(scale, FourierSeries.Term(triangle, 1).SineFactor, 1e-12);
        Assert.Equal(-scale / 9, FourierSeries.Term(triangle, 3).SineFactor, 1e-12);
        Assert.Equal(scale / 25, FourierSeries.Term(triangle, 5).SineFactor, 1e-12);
        Assert.Equal(-scale / 49, FourierSeries.Term(triangle, 7).SineFactor, 1e-12);
        Assert.Equal(0, FourierSeries.Term(triangle, 2).AmplitudeFactor, 1e-12);
    }

    /// <summary>
    /// Bronstein, Semendjajew, Taschenbuch der Mathematik, table of Fourier expansions: x = 2·(sin x − sin 2x / 2 + …)
    /// for −π &lt; x &lt; π. Worked by hand: with x = θ − π the sawtooth θ/π − 1 becomes −2/π·Σ sin nθ / n,
    /// so b_n = −2/(nπ) for all n.
    /// </summary>
    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(10)]
    public void TheSawtoothHasAllHarmonicsTwoOverNPi(int order)
    {
        FourierTerm term = FourierSeries.Term(new Waveform(WaveformShape.Sawtooth), order);

        Assert.Equal(-2 / (order * Math.PI), term.SineFactor, 1e-12);
        Assert.Equal(0, term.CosineFactor, 1e-12);
    }

    /// <summary>
    /// Gibbs phenomenon, worked by hand: the partial sum of the square wave up to the order 2K − 1 peaks at
    /// x = π/(2K) with the value 2/π·Si(π) = 2/π · 1.851937 = 1.17898 for large K. That is an overshoot of
    /// 0.0895 times the jump height 2Û, the "about 9 %" of the hint.
    /// </summary>
    [Fact]
    public void TheSquareWaveSumOvershootsByTheGibbsConstant()
    {
        var square = new Waveform(WaveformShape.Square);
        IReadOnlyList<FourierTerm> terms = FourierSeries.Terms(square, 999);

        // Order 999 = 2K − 1 with K = 500, so the peak lies at x = π/1000, the period fraction 1/2000.
        double peak = FourierSeries.PartialSumAt(square, terms, 1.0 / 2000);

        Assert.Equal(1.17898, peak, 1e-3);
    }

    /// <summary>
    /// Worked by hand: U = Û/2, ū = Û/π and U₁ = Û/(2√2), so
    /// THD = √(1/4 − 1/π² − 1/8) / (1/(2√2)) = √(0.0236790) / 0.353553 = 43.52 %.
    /// </summary>
    [Fact]
    public void TheHalfWaveRectifiedSineHasADistortionOf43Percent()
    {
        double? distortion = FourierSeries.TotalHarmonicDistortion(new Waveform(WaveformShape.HalfWaveRectified));

        Assert.Equal(0.435236, distortion!.Value, 1e-6);
    }

    /// <summary>
    /// Worked by hand from the textbook formula of the phase-controlled sine,
    /// U = Û/√2·√(1 − α/π + sin 2α / (2π)). At α = 60°: 1 − 1/3 + 0.866025/6.283185 = 0.804499,
    /// so U = 0.707107·0.896939 = 0.634231·Û. The rectified mean is Û·(1 + cos α)/π = 1.5/π = 0.477465·Û.
    /// </summary>
    [Fact]
    public void TheDimmerAtSixtyDegreesMatchesTheClosedForm()
    {
        var dimmer = new Waveform(WaveformShape.PhaseControlledSine, 60);

        Assert.Equal(0.634231381, dimmer.RmsFactor, 1e-9);
        Assert.Equal(1.5 / Math.PI, dimmer.RectifiedMeanFactor, 1e-12);
    }

    /// <summary>
    /// Worked by hand: with half-wave symmetry, a_n = 2/π·∫ sin θ·cos nθ dθ from α to π gives
    /// a_n = 1/π·((cos (n+1)α − 1)/(n+1) − (cos (n−1)α − 1)/(n−1)). At α = 90° and n = 3:
    /// a₃ = 1/π·(0/4 − (−2)/2) = 1/π. b₃ = −1/π·(sin 2α / 2 − sin 4α / 4) = 0.
    /// The fundamental has a₁ = −1/π and b₁ = 0.5, so Û₃/Û₁ = 0.318310/0.592723 = 53.70 %.
    /// </summary>
    [Fact]
    public void TheDimmerAtNinetyDegreesHasAStrongThirdHarmonic()
    {
        var dimmer = new Waveform(WaveformShape.PhaseControlledSine, 90);
        FourierTerm third = FourierSeries.Term(dimmer, 3);

        Assert.Equal(1 / Math.PI, third.CosineFactor, 1e-10);
        Assert.Equal(0, third.SineFactor, 1e-10);
        Assert.Equal(0.537029, third.AmplitudeFactor / FourierSeries.Term(dimmer, 1).AmplitudeFactor, 1e-6);
    }

    /// <summary>
    /// Worked by hand: at α = 90° the fundamental has Û₁² = 0.25 + 1/π² = 0.351321, so U₁² = 0.175660,
    /// and U² = 0.25. THD = √(0.25 − 0.175660) / √0.175660 = 65.05 %.
    /// </summary>
    [Fact]
    public void TheDimmerAtNinetyDegreesHasADistortionOf65Percent()
    {
        double? distortion = FourierSeries.TotalHarmonicDistortion(new Waveform(WaveformShape.PhaseControlledSine, 90));

        Assert.Equal(0.650538, distortion!.Value, 1e-6);
    }

    /// <summary>
    /// THD as IEC 61000-2-2 and IEEE 519 define it relates the harmonics to the fundamental. Worked by hand: the
    /// relation to THD_R follows from U² = U₁² + U_h², so THD_R = THD_F / √(1 + THD_F²). THD_F = 5 % gives
    /// THD_R = 0.05/√1.0025 = 4.9938 %, and THD_F = 100 % gives THD_R = 1/√2 = 70.71 %.
    /// </summary>
    [Theory]
    [InlineData(0.05, 0.0499376)]
    [InlineData(1.0, 0.7071068)]
    public void TheDistortionToTheRmsValueFollowsFromTheDistortionToTheFundamental(double toFundamental, double toRms)
    {
        var harmonics = new Harmonics(0, 1, [new Harmonic(5, toFundamental)]);

        Assert.Equal(toFundamental, harmonics.DistortionToFundamental, 1e-12);
        Assert.Equal(toRms, harmonics.DistortionToRms, 1e-7);
    }

    /// <summary>
    /// Parseval's theorem, worked by hand: the RMS values of the harmonics add as squares to the RMS value of the
    /// AC part, Σ U_n² = U² − ū². Above the order 20000 the largest tail is that of the square wave with
    /// U_n² = 8/(nπ)² for odd n, about 4/(π²·20000) = 2.0e-5.
    /// </summary>
    [Theory]
    [InlineData(WaveformShape.Sine)]
    [InlineData(WaveformShape.FullWaveRectified)]
    [InlineData(WaveformShape.HalfWaveRectified)]
    [InlineData(WaveformShape.Square)]
    [InlineData(WaveformShape.Triangle)]
    [InlineData(WaveformShape.Sawtooth)]
    [InlineData(WaveformShape.Pulse, 0.3)]
    public void TheHarmonicsAddUpToTheAcRmsValue(WaveformShape shape, double parameter = 0.5)
    {
        var waveform = new Waveform(shape, parameter);
        double sum = FourierSeries.Terms(waveform, 20000).Sum(term => term.RmsFactor * term.RmsFactor);

        Assert.Equal(waveform.AcRmsFactor * waveform.AcRmsFactor, sum, 3e-5);
    }
}

namespace EeCalc.Core;

/// <summary>
/// One harmonic n·f of a Fourier series, a_n·cos(nωt) + b_n·sin(nωt), relative to the peak Û of the waveform.
/// </summary>
public readonly record struct FourierTerm(int Order, double CosineFactor, double SineFactor)
{
    /// <summary>
    /// The peak of the harmonic, √(a_n² + b_n²).
    /// </summary>
    public double AmplitudeFactor => Math.Sqrt(CosineFactor * CosineFactor + SineFactor * SineFactor);

    public double RmsFactor => AmplitudeFactor / Math.Sqrt(2);

    /// <summary>
    /// The phase φ_n of the harmonic written as a sine, Ĉ_n·sin(nωt + φ_n), in degrees.
    /// </summary>
    public double SinePhaseDegree => Phasor.ToDegree(Math.Atan2(CosineFactor, SineFactor));

    public double ValueAt(double periodFraction)
    {
        double angle = 2 * Math.PI * Order * periodFraction;
        return CosineFactor * Math.Cos(angle) + SineFactor * Math.Sin(angle);
    }
}

/// <summary>
/// The Fourier series u(t) = ū + Σ (a_n·cos nωt + b_n·sin nωt) of the waveforms of <see cref="Waveform"/>.
/// The fundamental frequency is that of the waveform. For the rectified sines it is that of the sine before the rectifier,
/// so a bridge rectifier on 50 Hz has its harmonics at 100 Hz, 200 Hz and so on (n = 2, 4, …).
/// </summary>
/// <remarks>
/// The coefficients are the closed forms of the textbooks, for example 4Û/(nπ) for the odd harmonics of the square
/// wave, 8Û/(n²π²) for the triangle and 2Û/(nπ) for the sawtooth. Only the phase-controlled sine is integrated
/// numerically, piece by piece over the conducting intervals, where it is smooth.
/// </remarks>
public static class FourierSeries
{
    public static IReadOnlyList<FourierTerm> Terms(Waveform waveform, int highestOrder)
    {
        if (highestOrder < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(highestOrder), highestOrder, "At least the fundamental is needed.");
        }

        return Enumerable.Range(1, highestOrder).Select(order => Term(waveform, order)).ToList();
    }

    public static FourierTerm Term(Waveform waveform, int order)
    {
        // The closed forms divide by n, so order 0 would give an infinite sawtooth term instead of the mean.
        if (order < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(order), order, "A harmonic has an order of at least 1. The mean is MeanFactor.");
        }

        int n = order;
        bool isOdd = n % 2 == 1;

        return waveform.Shape switch
        {
            WaveformShape.Sine => new FourierTerm(n, 0, n == 1 ? 1 : 0),
            WaveformShape.Square => new FourierTerm(n, 0, isOdd ? 4 / (n * Math.PI) : 0),
            WaveformShape.Triangle => new FourierTerm(n, 0, isOdd ? 8 / (n * n * Math.PI * Math.PI) * OddSign(n) : 0),
            WaveformShape.Sawtooth => new FourierTerm(n, 0, -2 / (n * Math.PI)),
            WaveformShape.Pulse => PulseTerm(n, waveform.Parameter),
            WaveformShape.HalfWaveRectified => n == 1
                ? new FourierTerm(1, 0, 0.5)
                : new FourierTerm(n, isOdd ? 0 : -2 / (Math.PI * (n * n - 1)), 0),
            WaveformShape.FullWaveRectified => new FourierTerm(n, isOdd ? 0 : -4 / (Math.PI * (n * n - 1)), 0),
            _ => NumericTerm(waveform, n),
        };
    }

    /// <summary>
    /// The value of the sum of the mean and the harmonics up to the order, for the chart that shows how the series
    /// approaches the waveform (with the overshoot of the Gibbs phenomenon at jumps).
    /// </summary>
    public static double PartialSumAt(Waveform waveform, IReadOnlyList<FourierTerm> terms, double periodFraction)
    {
        return waveform.MeanFactor + terms.Sum(term => term.ValueAt(periodFraction));
    }

    /// <summary>
    /// The total harmonic distortion relative to the fundamental. Without a highest order it is √(U² − ū² − U₁²) / U₁
    /// from the exact RMS value, so all harmonics up to infinity are included. With the highest order H it is
    /// √(U₂² + … + U_H²) / U₁, as IEC 61000-2-2 (H = 40) and IEEE 519 (H = 50) define it.
    /// Null if the waveform has no fundamental, like |sin|.
    /// </summary>
    public static double? TotalHarmonicDistortion(Waveform waveform, int? highestOrder = null)
    {
        if (highestOrder < 2)
        {
            throw new ArgumentOutOfRangeException(nameof(highestOrder), highestOrder, "The THD needs at least the order 2.");
        }

        double fundamental = Term(waveform, 1).RmsFactor;

        if (fundamental < 1e-12)
        {
            return null;
        }

        if (highestOrder is int orders)
        {
            double sum = Enumerable.Range(2, orders - 1).Sum(order => Square(Term(waveform, order).RmsFactor / fundamental));
            return Math.Sqrt(sum);
        }

        double harmonicsSquared = waveform.AcRmsFactor * waveform.AcRmsFactor - fundamental * fundamental;
        return Math.Sqrt(Math.Max(0, harmonicsSquared)) / fundamental;
    }

    private static double Square(double value) => value * value;

    /// <summary>
    /// +1 for n = 1, 5, 9, … and −1 for n = 3, 7, 11, …
    /// </summary>
    private static double OddSign(int n) => (n - 1) / 2 % 2 == 0 ? 1 : -1;

    /// <summary>
    /// a_n = sin(2πnD)/(πn), b_n = (1 − cos(2πnD))/(πn), so the amplitude is 2·|sin(πnD)|/(πn).
    /// </summary>
    private static FourierTerm PulseTerm(int n, double dutyCycle)
    {
        double angle = 2 * Math.PI * n * dutyCycle;
        return new FourierTerm(n, Math.Sin(angle) / (Math.PI * n), (1 - Math.Cos(angle)) / (Math.PI * n));
    }

    /// <summary>
    /// a_n = 2/T·∫u·cos(nωt) dt and b_n = 2/T·∫u·sin(nωt) dt with Simpson's rule over each conducting interval.
    /// </summary>
    private static FourierTerm NumericTerm(Waveform waveform, int n)
    {
        double firing = Phasor.ToRadian(waveform.Parameter);
        double cosine = 0;
        double sine = 0;

        // The two conducting intervals in radians of the fundamental: α to π and π + α to 2π.
        foreach (double start in new[] { firing, Math.PI + firing })
        {
            double end = start - firing + Math.PI;
            cosine += Simpson(theta => Math.Sin(theta) * Math.Cos(n * theta), start, end);
            sine += Simpson(theta => Math.Sin(theta) * Math.Sin(n * theta), start, end);
        }

        return new FourierTerm(n, cosine / Math.PI, sine / Math.PI);
    }

    private static double Simpson(Func<double, double> function, double start, double end)
    {
        const int intervals = 2000;
        double step = (end - start) / intervals;
        double sum = function(start) + function(end);

        for (int index = 1; index < intervals; index++)
        {
            sum += function(start + index * step) * (index % 2 == 1 ? 4 : 2);
        }

        return sum * step / 3;
    }
}

namespace EeCalc.Core;

/// <summary>
/// One harmonic with its order n and its RMS value.
/// </summary>
public readonly record struct Harmonic(int Order, double Rms);

/// <summary>
/// A distorted voltage or current from the RMS values of its DC part, its fundamental and its harmonics,
/// for example from the harmonic analysis of a power analyzer.
/// </summary>
/// <remarks>
/// The RMS values of different frequencies add as squares: U = √(U₀² + U₁² + ΣU_n²), whatever their phases are.
/// THD_F = √ΣU_n² / U₁ relates the harmonics to the fundamental, as IEC 61000 does. THD_R = √ΣU_n² / U relates them to
/// the whole RMS value, which is the distortion factor ("Klirrfaktor") of German textbooks. Only THD_R is always ≤ 1.
/// For a current drawn from a sinusoidal voltage, only the fundamental carries active power. So the power factor is
/// λ = P/S = (I₁/I)·cos φ₁, the share of the fundamental times the displacement factor.
/// </remarks>
public sealed class Harmonics
{
    public Harmonics(double dcValue, double fundamentalRms, IReadOnlyList<Harmonic> harmonics)
    {
        Guard.Finite(dcValue);
        Guard.Positive(fundamentalRms);

        foreach (Harmonic harmonic in harmonics)
        {
            if (harmonic.Order < 2)
            {
                throw new ArgumentOutOfRangeException(nameof(harmonics), harmonic.Order, "A harmonic has an order of at least 2.");
            }

            Guard.NotNegative(harmonic.Rms);
        }

        DcValue = dcValue;
        FundamentalRms = fundamentalRms;
        Items = harmonics;

        Guard.Finite(TotalRms);
    }

    public double DcValue { get; }

    public double FundamentalRms { get; }

    public IReadOnlyList<Harmonic> Items { get; }

    /// <summary>
    /// √Σ(U_n/U₁)², the harmonics relative to the fundamental. All sums are formed with ratios, so very small
    /// or very large values do not underflow or overflow when they are squared.
    /// </summary>
    public double DistortionToFundamental => Math.Sqrt(Items.Sum(harmonic => Square(harmonic.Rms / FundamentalRms)));

    /// <summary>
    /// U / U₁ = √((U₀/U₁)² + 1 + THD_F²).
    /// </summary>
    private double TotalToFundamental => Math.Sqrt(Square(DcValue / FundamentalRms) + 1 + Square(DistortionToFundamental));

    /// <summary>
    /// √ΣU_n², the RMS value of all harmonics together, without the fundamental and the DC part.
    /// </summary>
    public double HarmonicRms => FundamentalRms * DistortionToFundamental;

    public double TotalRms => FundamentalRms * TotalToFundamental;

    /// <summary>
    /// THD_R, relative to the RMS value.
    /// </summary>
    public double DistortionToRms => DistortionToFundamental / TotalToFundamental;

    /// <summary>
    /// I₁ / I, the share of the fundamental in the RMS value.
    /// </summary>
    public double FundamentalShare => 1 / TotalToFundamental;

    /// <summary>
    /// λ = (I₁ / I)·cos φ₁ for a current on a sinusoidal voltage. cos φ₁ = 0 is allowed here, because a purely reactive
    /// fundamental, for example a choke, is a real case with λ = 0.
    /// </summary>
    public double PowerFactor(double displacementFactor)
    {
        if (!(displacementFactor >= 0 && displacementFactor <= 1))
        {
            throw new ArgumentOutOfRangeException(nameof(displacementFactor), displacementFactor, "cos φ₁ must lie between 0 and 1.");
        }

        return FundamentalShare * displacementFactor;
    }

    /// <summary>
    /// The distortion power D = U·√(I₀² + ΣI_n²) on a sinusoidal voltage U, so that S² = P² + Q₁² + D².
    /// It is written as U·I₁·√((I₀/I₁)² + THD_F²), because the squares of tiny currents would underflow to 0.
    /// </summary>
    public double DistortionPower(double voltage)
    {
        Guard.Positive(voltage);
        return voltage * FundamentalRms * Math.Sqrt(Square(DcValue / FundamentalRms) + Square(DistortionToFundamental));
    }

    /// <summary>
    /// TDD = √ΣI_n² / I_L of IEEE 519, the harmonics relative to the maximum demand load current I_L instead of I₁.
    /// </summary>
    public double DistortionToDemandCurrent(double demandCurrent)
    {
        Guard.Positive(demandCurrent);
        return FundamentalRms / demandCurrent * DistortionToFundamental;
    }

    private static double Square(double value) => value * value;
}

namespace EeCalc.Core;

/// <summary>
/// A loaded voltage divider: R1 from the input to the output, R2 from the output to ground,
/// and an optional load R_L in parallel to R2.
/// </summary>
public sealed class VoltageDivider
{
    public VoltageDivider(double inputVolt, double upperOhm, double lowerOhm, double? loadOhm = null)
    {
        Guard.Finite(inputVolt);
        Guard.Positive(upperOhm);
        Guard.Positive(lowerOhm);

        InputVolt = inputVolt;
        UpperOhm = upperOhm;
        LowerOhm = lowerOhm;

        if (loadOhm is double load)
        {
            Guard.Positive(load);
            LoadOhm = load;
        }
    }

    public double InputVolt { get; }

    public double UpperOhm { get; }

    public double LowerOhm { get; }

    public double? LoadOhm { get; }

    /// <summary>
    /// R2 ∥ R_L, or R2 alone without a load.
    /// </summary>
    public double LowerWithLoadOhm => LoadOhm is double load ? LowerOhm * load / (LowerOhm + load) : LowerOhm;

    public double UnloadedOutputVolt => InputVolt * LowerOhm / (UpperOhm + LowerOhm);

    /// <summary>
    /// U_out / U_in = (R2 ∥ R_L) / (R1 + R2 ∥ R_L). It depends only on the resistors, so it also exists at U_in = 0.
    /// </summary>
    public double Ratio => LowerWithLoadOhm / (UpperOhm + LowerWithLoadOhm);

    public double OutputVolt => InputVolt * Ratio;

    /// <summary>
    /// The current from the input through R1.
    /// </summary>
    public double InputCurrentAmpere => InputVolt / (UpperOhm + LowerWithLoadOhm);

    public double UpperPowerWatt => Math.Pow(InputVolt - OutputVolt, 2) / UpperOhm;

    public double LowerPowerWatt => OutputVolt * OutputVolt / LowerOhm;

    /// <summary>
    /// Seen from the load, the divider is a source with the unloaded output voltage and R1 ∥ R2 as its resistance.
    /// </summary>
    public double SourceResistanceOhm => UpperOhm * LowerOhm / (UpperOhm + LowerOhm);

    /// <summary>
    /// How much the load lowers the output, in percent of the unloaded output (negative). Seen as U₀ behind R_i,
    /// U_out / U₀ − 1 = −R_i / (R_i + R_L). So the value does not depend on U_in and has no 0/0 at U_in = 0.
    /// </summary>
    public double LoadDeviationPercent => LoadOhm is double load ? -SourceResistanceOhm / (SourceResistanceOhm + load) * 100 : 0;
}

/// <summary>
/// A pair of standard resistors for a divider ratio U_out / U_in = R2 / (R1 + R2).
/// </summary>
public readonly record struct DividerPair(double UpperOhm, double LowerOhm)
{
    public double Ratio => LowerOhm / (UpperOhm + LowerOhm);

    public double TotalOhm => UpperOhm + LowerOhm;
}

/// <summary>
/// Chooses two standard resistors for a voltage divider.
/// </summary>
/// <remarks>
/// Rounding R1 and R2 to the nearest standard value one by one often gives a poor ratio. So every standard value
/// for R2 in a range around the wanted total is tried, R1 is rounded to its nearest standard values, and the pair
/// with the smallest ratio error wins. The total may lie within a factor of √10 of the wanted total, because only
/// the ratio is important for the output voltage and the total only sets the current.
/// </remarks>
public static class DividerDesign
{
    /// <summary>
    /// Two ratio errors that differ by less than this relative amount count as equal.
    /// </summary>
    private const double TieTolerance = 1e-9;

    /// <summary>
    /// R1 is tried with every standard value within this factor of its nearest standard value. The factor is larger
    /// than the widest step of E6 (about 1.5), so the neighbors below and above are always included.
    /// </summary>
    private const double UpperCandidateSpan = 1.6;

    public static DividerPair BestPair(double ratio, double approximateTotalOhm, ESeries series)
    {
        if (!(ratio > 0 && ratio < 1))
        {
            throw new ArgumentOutOfRangeException(nameof(ratio), ratio, "The ratio must lie between 0 and 1.");
        }

        Guard.Positive(approximateTotalOhm);

        double lowestTotal = approximateTotalOhm / Math.Sqrt(10);
        double highestTotal = approximateTotalOhm * Math.Sqrt(10);

        DividerPair? best = null;
        double bestError = double.PositiveInfinity;

        foreach (double lower in StandardValue.Between(lowestTotal * ratio, highestTotal * ratio, series))
        {
            double idealUpper = lower * (1 - ratio) / ratio;

            foreach (double upper in UpperCandidates(idealUpper, series))
            {
                var pair = new DividerPair(upper, lower);

                if (pair.TotalOhm < lowestTotal || pair.TotalOhm > highestTotal)
                {
                    continue;
                }

                double error = Math.Abs(pair.Ratio / ratio - 1);

                // Of two pairs with the same ratio, for example 1 kΩ and 2 kΩ against 10 kΩ and 20 kΩ,
                // the one with the total nearer to the wanted total is kept.
                bool isBetter = error < bestError * (1 - TieTolerance)
                    || (error <= bestError * (1 + TieTolerance) && best is DividerPair current
                        && Math.Abs(Math.Log(pair.TotalOhm / approximateTotalOhm)) < Math.Abs(Math.Log(current.TotalOhm / approximateTotalOhm)));

                if (isBetter)
                {
                    best = pair;
                    bestError = error;
                }
            }
        }

        // The range of R2 always spans a whole decade, so there is always at least one pair.
        return best ?? throw new InvalidOperationException("No pair of standard values was found.");
    }

    private static IEnumerable<double> UpperCandidates(double idealUpper, ESeries series)
    {
        double nearest = StandardValue.Nearest(idealUpper, series);
        return StandardValue.Between(nearest / UpperCandidateSpan, nearest * UpperCandidateSpan, series);
    }
}

using System.Numerics;

namespace EeCalc.Core;

public enum FilterType
{
    LowPass,
    HighPass,
}

/// <summary>
/// The two parts of a first-order filter besides R.
/// </summary>
public enum FilterParts
{
    Rc,
    Rl,
}

/// <summary>
/// An RC or RL low-pass or high-pass of the first order, driven by an ideal voltage source, with or without a load
/// resistance R_L across the output.
/// </summary>
/// <remarks>
/// RC low-pass: R in series, output across C. RC high-pass: C in series, output across R.
/// RL low-pass: L in series, output across R. RL high-pass: R in series, output across L.
/// All four have one time constant τ (R·C or L/R) and the corner f_c = 1 / (2π·τ), where the output is 3 dB below
/// the passband and the phase is ±45°. With the normalized frequency Ω = f / f_c, the transfer functions are:
/// H_LP = K / (1 + jΩ) and H_HP = K·jΩ / (1 + jΩ).
/// A load R_L across the output is seen by the source through R in parallel with R_L (Thévenin), so τ uses R ∥ R_L.
/// The corner and the parts for a corner come from FirstOrderCorner in calc-kit.
/// Where R is the series part (RC low-pass, RL high-pass), the load also divides the passband down to
/// K = R_L / (R + R_L). Where L or C is the series part, R_L lies parallel to R and K stays 1.
/// </remarks>
public static class FirstOrderFilter
{
    /// <summary>
    /// The passband gain K: R_L / (R + R_L) when R is the series part (RC low-pass, RL high-pass), else 1.
    /// Without a load (null) it is 1.
    /// </summary>
    public static double PassbandGain(FilterParts parts, FilterType type, double resistanceOhm, double? loadOhm)
    {
        Guard.Positive(resistanceOhm);

        if (loadOhm is not double load)
        {
            return 1;
        }

        Guard.Positive(load);
        bool isResistorInSeries = (parts == FilterParts.Rc) == (type == FilterType.LowPass);

        // R_L / (R + R_L) written as 1 / (1 + R/R_L), so a huge R_L cannot overflow the sum.
        return isResistorInSeries ? 1 / (1 + resistanceOhm / load) : 1;
    }

    /// <summary>
    /// H at the frequency, scaled by the passband gain K from <see cref="PassbandGain"/> (1 without a load).
    /// </summary>
    public static Complex Transfer(FilterType type, double frequencyHz, double cornerHz, double passbandGain = 1)
    {
        Guard.Positive(frequencyHz);
        Guard.Positive(cornerHz);
        Guard.Positive(passbandGain);

        var normalized = new Complex(0, frequencyHz / cornerHz);

        return passbandGain * (type == FilterType.LowPass ? 1 / (1 + normalized) : normalized / (1 + normalized));
    }

    /// <summary>
    /// The gain 20·lg|H| in dB: 20·lg K in the passband, 3.01 dB less at the corner, and a change of 20 dB per decade
    /// far from the passband. Without a load K = 1, so the gain is 0 dB in the passband.
    /// </summary>
    public static double GainDb(FilterType type, double frequencyHz, double cornerHz, double passbandGain = 1)
    {
        Guard.Positive(frequencyHz);
        Guard.Positive(cornerHz);
        Guard.Positive(passbandGain);

        // Both filters have |H|² = 1 / (1 + n²), with n = f/f_c for the low-pass and n = f_c/f for the high-pass.
        // Working with n instead of |H| keeps a frequency far from the corner from rounding |H| to zero.
        // For n > 1 the gain is split as −(20·lg n + 10·lg(1 + 1/n²)), so n² cannot overflow.
        double normalized = type == FilterType.LowPass ? frequencyHz / cornerHz : cornerHz / frequencyHz;

        double shape = normalized <= 1
            ? -Decibel.FromPowerRatio(1 + normalized * normalized)
            : -(2 * Decibel.FromPowerRatio(normalized) + Decibel.FromPowerRatio(1 + 1 / (normalized * normalized)));

        return Decibel.FromAmplitudeRatio(passbandGain) + shape;
    }

    public static double PhaseDegree(FilterType type, double frequencyHz, double cornerHz)
    {
        return Phasor.AngleDegree(Transfer(type, frequencyHz, cornerHz));
    }
}

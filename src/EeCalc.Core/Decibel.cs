namespace EeCalc.Core;

/// <summary>
/// Converts between linear ratios and decibels.
/// </summary>
/// <remarks>
/// Amplitude quantities like voltage, current and field strength are converted with 20·lg.
/// Power quantities are converted with 10·lg, because the power is proportional to the
/// square of the amplitude. Both ways therefore give the same dB value for the same signal across the same impedance.
/// </remarks>
public static class Decibel
{
    public static double FromAmplitudeRatio(double ratio)
    {
        Guard.Positive(ratio);
        return 20 * Math.Log10(ratio);
    }

    public static double ToAmplitudeRatio(double decibel)
    {
        return Math.Pow(10, decibel / 20);
    }

    public static double FromPowerRatio(double ratio)
    {
        Guard.Positive(ratio);
        return 10 * Math.Log10(ratio);
    }

    public static double ToPowerRatio(double decibel)
    {
        return Math.Pow(10, decibel / 10);
    }
}

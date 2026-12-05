namespace EeCalc.Core;

/// <summary>
/// A linear source as seen from its terminals: the open-circuit voltage U₀ behind the internal resistance R_i
/// (Thévenin), or the short-circuit current I_k parallel to R_i (Norton). Both describe the same source.
/// </summary>
public sealed class TheveninSource
{
    private TheveninSource(double openCircuitVolt, double internalOhm)
    {
        Guard.Positive(openCircuitVolt);
        Guard.Positive(internalOhm);

        OpenCircuitVolt = openCircuitVolt;
        InternalOhm = internalOhm;
    }

    public double OpenCircuitVolt { get; }

    public double InternalOhm { get; }

    public double ShortCircuitAmpere => OpenCircuitVolt / InternalOhm;

    /// <summary>
    /// The most power the source can give, into a load equal to R_i (power matching): U₀² / (4·R_i).
    /// </summary>
    public double AvailablePowerWatt => OpenCircuitVolt * OpenCircuitVolt / (4 * InternalOhm);

    public static TheveninSource FromVoltageAndResistance(double openCircuitVolt, double internalOhm)
    {
        return new TheveninSource(openCircuitVolt, internalOhm);
    }

    public static TheveninSource FromVoltageAndCurrent(double openCircuitVolt, double shortCircuitAmpere)
    {
        Guard.Positive(shortCircuitAmpere);
        return new TheveninSource(openCircuitVolt, openCircuitVolt / shortCircuitAmpere);
    }

    /// <summary>
    /// The source from two points of its load line, for example a battery measured with two loads:
    /// R_i = −ΔU / ΔI and U₀ = U₁ + R_i·I₁. The voltage must fall as the current rises.
    /// </summary>
    public static TheveninSource FromTwoLoads(double firstVolt, double firstAmpere, double secondVolt, double secondAmpere)
    {
        Guard.Finite(firstVolt);
        Guard.NotNegative(firstAmpere);
        Guard.Finite(secondVolt);
        Guard.NotNegative(secondAmpere);

        if (firstAmpere == secondAmpere)
        {
            throw new ArgumentException("The two currents must differ.");
        }

        double internalOhm = -(secondVolt - firstVolt) / (secondAmpere - firstAmpere);
        return new TheveninSource(firstVolt + internalOhm * firstAmpere, internalOhm);
    }

    public double LoadCurrentAmpere(double loadOhm)
    {
        Guard.Positive(loadOhm);
        return OpenCircuitVolt / (InternalOhm + loadOhm);
    }

    public double LoadVoltageVolt(double loadOhm) => LoadCurrentAmpere(loadOhm) * loadOhm;

    public double LoadPowerWatt(double loadOhm) => Math.Pow(LoadCurrentAmpere(loadOhm), 2) * loadOhm;

    /// <summary>
    /// The share of the power of U₀ that reaches the load: R_L / (R_L + R_i). It is 50 % at power matching.
    /// </summary>
    public double Efficiency(double loadOhm)
    {
        Guard.Positive(loadOhm);
        return loadOhm / (loadOhm + InternalOhm);
    }
}

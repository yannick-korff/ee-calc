namespace EeCalc.Core;

/// <summary>
/// The heat path of a power semiconductor or resistor: junction to case, case to heat sink (thermal pad or paste)
/// and heat sink to ambient, all in K/W. The heat flows through them in series, like a current through resistors.
/// </summary>
/// <remarks>
/// In steady state, every temperature difference is the power times the thermal resistance: ΔT = P·R_th.
/// So T_j = T_a + P·(R_thJC + R_thCS + R_thSA). Without a heat sink, R_thJA from the data sheet replaces the sum.
/// </remarks>
public sealed class ThermalPath
{
    public ThermalPath(double junctionToCaseKelvinPerWatt, double caseToSinkKelvinPerWatt, double sinkToAmbientKelvinPerWatt)
    {
        Guard.NotNegative(junctionToCaseKelvinPerWatt);
        Guard.NotNegative(caseToSinkKelvinPerWatt);
        Guard.NotNegative(sinkToAmbientKelvinPerWatt);

        JunctionToCase = junctionToCaseKelvinPerWatt;
        CaseToSink = caseToSinkKelvinPerWatt;
        SinkToAmbient = sinkToAmbientKelvinPerWatt;

        if (!(TotalKelvinPerWatt > 0))
        {
            throw new ArgumentException("The total thermal resistance must be greater than zero.");
        }
    }

    public double JunctionToCase { get; }

    public double CaseToSink { get; }

    public double SinkToAmbient { get; }

    public double TotalKelvinPerWatt => JunctionToCase + CaseToSink + SinkToAmbient;

    public double JunctionCelsius(double powerWatt, double ambientCelsius) => ambientCelsius + powerWatt * TotalKelvinPerWatt;

    public double CaseCelsius(double powerWatt, double ambientCelsius) => ambientCelsius + powerWatt * (CaseToSink + SinkToAmbient);

    public double SinkCelsius(double powerWatt, double ambientCelsius) => ambientCelsius + powerWatt * SinkToAmbient;

    /// <summary>
    /// The power that brings the junction to its limit: P = (T_j,max − T_a) / R_th.
    /// </summary>
    public double MaximumPowerWatt(double maximumJunctionCelsius, double ambientCelsius)
    {
        return (maximumJunctionCelsius - ambientCelsius) / TotalKelvinPerWatt;
    }

    /// <summary>
    /// The largest heat sink resistance that keeps the junction at its limit: (T_j,max − T_a)/P − R_thJC − R_thCS.
    /// Negative if no heat sink is good enough.
    /// </summary>
    public static double RequiredSinkKelvinPerWatt(
        double powerWatt, double maximumJunctionCelsius, double ambientCelsius, double junctionToCase, double caseToSink)
    {
        Guard.Positive(powerWatt);
        Guard.Finite(maximumJunctionCelsius);
        Guard.Finite(ambientCelsius);
        Guard.NotNegative(junctionToCase);
        Guard.NotNegative(caseToSink);

        return (maximumJunctionCelsius - ambientCelsius) / powerWatt - junctionToCase - caseToSink;
    }
}

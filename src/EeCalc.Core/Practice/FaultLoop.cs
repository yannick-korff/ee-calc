namespace EeCalc.Core;

/// <summary>
/// The tripping characteristic of a miniature circuit breaker after IEC 60898-1.
/// </summary>
public enum BreakerCurve
{
    /// <summary>
    /// Instantaneous release between 3 and 5 times the rated current.
    /// </summary>
    B,

    /// <summary>
    /// Instantaneous release between 5 and 10 times the rated current.
    /// </summary>
    C,

    /// <summary>
    /// Instantaneous release between 10 and 20 times the rated current.
    /// </summary>
    D,
}

/// <summary>
/// The fault loop of a final circuit in a TN system: a fault between the line conductor and the protective conductor
/// at the end of a cable, fed through the loop impedance of the supply.
/// </summary>
/// <remarks>
/// IEC 60364-4-41 requires Z_s·I_a ≤ U₀ for automatic disconnection. A miniature circuit breaker meets the
/// disconnection time of 0.4 s when the fault current reaches the upper limit of its instantaneous release, 5, 10 or 20
/// times I_n (IEC 60898-1). The conductors are taken at the chosen temperature, 80 °C in Beiblatt 5 to DIN VDE 0100,
/// and the voltage with the factor c_min = 0.95 of CLC/TR 50480 for the lowest fault current. The reactance of the cable
/// and the angle between the supply and the cable impedance are neglected, which is on the safe side for small
/// cross-sections.
/// </remarks>
public sealed class FaultLoop
{
    public const double MinimumVoltageFactor = 0.95;

    public FaultLoop(double phaseVolt, double supplyLoopOhm, ConductorMaterial material, double lengthMeter,
        double lineSquareMillimeter, double protectiveSquareMillimeter, double temperatureCelsius)
    {
        Guard.Positive(phaseVolt);
        Guard.NotNegative(supplyLoopOhm);
        Guard.Positive(lengthMeter);
        Guard.Positive(lineSquareMillimeter);
        Guard.Positive(protectiveSquareMillimeter);

        PhaseVolt = phaseVolt;
        SupplyLoopOhm = supplyLoopOhm;
        LengthMeter = lengthMeter;
        LineOhm = ConductorResistance.Ohm(material, lengthMeter, lineSquareMillimeter, temperatureCelsius);
        ProtectiveOhm = ConductorResistance.Ohm(material, lengthMeter, protectiveSquareMillimeter, temperatureCelsius);
    }

    public double PhaseVolt { get; }

    /// <summary>
    /// Z_e, the loop impedance of the supply up to the start of the cable, measured or given by the network operator.
    /// </summary>
    public double SupplyLoopOhm { get; }

    public double LengthMeter { get; }

    public double LineOhm { get; }

    public double ProtectiveOhm { get; }

    /// <summary>
    /// Z_s = Z_e + R_L + R_PE at the end of the cable.
    /// </summary>
    public double LoopOhm => SupplyLoopOhm + LineOhm + ProtectiveOhm;

    /// <summary>
    /// The lowest single-phase fault current, I_k1 = c_min·U₀ / Z_s.
    /// </summary>
    public double FaultAmpere => MinimumVoltageFactor * PhaseVolt / LoopOhm;

    /// <summary>
    /// The largest loop impedance at which the breaker still trips instantaneously: Z_s,max = c_min·U₀ / I_a.
    /// </summary>
    public double MaximumLoopOhm(double tripAmpere)
    {
        Guard.Positive(tripAmpere);
        return MinimumVoltageFactor * PhaseVolt / tripAmpere;
    }

    /// <summary>
    /// The longest cable of this kind that still meets the condition: (Z_s,max − Z_e) / (R_L + R_PE per meter).
    /// Zero if the supply alone is already too high.
    /// </summary>
    public double MaximumLengthMeter(double tripAmpere)
    {
        double perMeter = (LineOhm + ProtectiveOhm) / LengthMeter;
        return Math.Max(0, (MaximumLoopOhm(tripAmpere) - SupplyLoopOhm) / perMeter);
    }

    public static double TripMultiple(BreakerCurve curve) => curve switch
    {
        BreakerCurve.B => 5,
        BreakerCurve.C => 10,
        _ => 20,
    };

    /// <summary>
    /// I_a, the current that surely trips the breaker instantaneously: the upper limit of its curve times I_n.
    /// </summary>
    public static double TripAmpere(BreakerCurve curve, double ratedAmpere)
    {
        Guard.Positive(ratedAmpere);
        return TripMultiple(curve) * ratedAmpere;
    }
}

using System.Numerics;

namespace EeCalc.Core;

/// <summary>
/// The arrangement of R, L and C.
/// </summary>
public enum NetworkTopology
{
    /// <summary>
    /// R, L and C in series. A missing part is left out of the chain, so a missing C acts as a short circuit.
    /// </summary>
    Series,

    /// <summary>
    /// R, L and C in parallel. A missing part is an open circuit.
    /// </summary>
    Parallel,

    /// <summary>
    /// A real coil (R in series with L) parallel to C, as in a resonant tank.
    /// </summary>
    CoilParallelCapacitor,
}

/// <summary>
/// The complex impedance of R, L and C at a frequency, Z = R + jX with X_L = ωL and X_C = −1/(ωC),
/// so an inductive impedance has a positive imaginary part. Every part is optional (null).
/// </summary>
public sealed class AcNetwork
{
    public AcNetwork(NetworkTopology topology, double? resistanceOhm, double? inductanceHenry, double? capacitanceFarad)
    {
        GuardOptional(resistanceOhm, allowZero: true);
        GuardOptional(inductanceHenry, allowZero: true);
        GuardOptional(capacitanceFarad, allowZero: false);

        if (resistanceOhm is null && inductanceHenry is null && capacitanceFarad is null)
        {
            throw new ArgumentException("At least one part is needed.");
        }

        Topology = topology;
        ResistanceOhm = resistanceOhm;
        InductanceHenry = inductanceHenry;
        CapacitanceFarad = capacitanceFarad;
    }

    public NetworkTopology Topology { get; }

    public double? ResistanceOhm { get; }

    public double? InductanceHenry { get; }

    public double? CapacitanceFarad { get; }

    /// <summary>
    /// The impedance at the frequency. The frequency is greater than zero, so a capacitor alone never gives an open circuit.
    /// In the parallel topology and in the coil topology, L and C without R (or with R = 0 in the coil) give an open
    /// circuit at exactly their resonance frequency. This is returned as an infinite impedance.
    /// </summary>
    public Complex ImpedanceAt(double frequencyHz)
    {
        Guard.Positive(frequencyHz);
        double omega = 2 * Math.PI * frequencyHz;

        Complex resistor = ResistanceOhm ?? 0;
        Complex inductor = new(0, omega * (InductanceHenry ?? 0));
        Complex? capacitor = CapacitanceFarad is double capacitance ? new Complex(0, -1 / (omega * capacitance)) : null;

        return Topology switch
        {
            NetworkTopology.Series => resistor + inductor + (capacitor ?? 0),
            NetworkTopology.Parallel => ParallelOfPresent(omega),
            // Without R and L, the coil branch is left out (open), not a short circuit, so only C remains.
            _ when ResistanceOhm is null && InductanceHenry is null => capacitor!.Value,
            _ => capacitor is Complex parallelCapacitor ? Phasor.Parallel(resistor + inductor, parallelCapacitor) : resistor + inductor,
        };
    }

    /// <summary>
    /// The admittances of the parts that are present add up. A part with 0 Ω (R = 0 or L = 0) shorts the whole network.
    /// </summary>
    private Complex ParallelOfPresent(double omega)
    {
        Complex admittance = 0;

        if (ResistanceOhm is double resistance)
        {
            if (resistance == 0)
            {
                return 0;
            }

            admittance += 1 / resistance;
        }

        if (InductanceHenry is double inductance)
        {
            if (inductance == 0)
            {
                return 0;
            }

            admittance += new Complex(0, -1 / (omega * inductance));
        }

        if (CapacitanceFarad is double capacitance)
        {
            admittance += new Complex(0, omega * capacitance);
        }

        return admittance == Complex.Zero ? new Complex(double.PositiveInfinity, 0) : 1 / admittance;
    }

    private static void GuardOptional(double? value, bool allowZero)
    {
        if (value is not double number)
        {
            return;
        }

        if (allowZero)
        {
            Guard.NotNegative(number);
        }
        else
        {
            Guard.Positive(number);
        }
    }
}

/// <summary>
/// Converts an impedance at one frequency into an equivalent series circuit (R_s with L_s or C_s) and an
/// equivalent parallel circuit (R_p with L_p or C_p). Both have the same impedance at this frequency only.
/// </summary>
public readonly record struct EquivalentCircuit(double ResistanceOhm, double? InductanceHenry, double? CapacitanceFarad)
{
    public static EquivalentCircuit Series(Complex impedance, double frequencyHz)
    {
        double omega = 2 * Math.PI * frequencyHz;
        double reactance = impedance.Imaginary;

        return reactance switch
        {
            > 0 => new EquivalentCircuit(impedance.Real, reactance / omega, null),
            < 0 => new EquivalentCircuit(impedance.Real, null, -1 / (omega * reactance)),
            _ => new EquivalentCircuit(impedance.Real, null, null),
        };
    }

    /// <summary>
    /// From the admittance Y = 1/Z = G + jB: R_p = 1/G, an inductor for B &lt; 0 with L_p = −1/(ωB),
    /// a capacitor for B &gt; 0 with C_p = B/ω. A purely reactive impedance has R_p = ∞.
    /// </summary>
    public static EquivalentCircuit Parallel(Complex impedance, double frequencyHz)
    {
        double omega = 2 * Math.PI * frequencyHz;
        Complex admittance = 1 / impedance;
        double resistance = admittance.Real == 0 ? double.PositiveInfinity : 1 / admittance.Real;

        return admittance.Imaginary switch
        {
            < 0 => new EquivalentCircuit(resistance, -1 / (omega * admittance.Imaginary), null),
            > 0 => new EquivalentCircuit(resistance, null, admittance.Imaginary / omega),
            _ => new EquivalentCircuit(resistance, null, null),
        };
    }
}

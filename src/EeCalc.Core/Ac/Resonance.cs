namespace EeCalc.Core;

/// <summary>
/// The resonance of a series RLC circuit, a parallel RLC circuit or a real coil parallel to a capacitor.
/// </summary>
/// <remarks>
/// Series and parallel RLC resonate at f₀ = 1 / (2π·√(L·C)), where the impedance is real and equal to R.
/// With the characteristic impedance Z₀ = √(L/C), the quality factor is Q = Z₀/R in series and Q = R/Z₀ in parallel.
/// The −3 dB bandwidth is B = f₀/Q, between f₁,₂ = f₀·(√(1 + 1/(4Q²)) ∓ 1/(2Q)), exactly for both.
/// The coil with its series resistance R parallel to C has a real impedance at
/// f₀ = 1/(2π)·√(1/(L·C) − R²/L²), where it is L/(R·C), the dynamic resistance. Its Q is that of the coil, ω₀·L/R,
/// and the bandwidth f₀/Q is then an approximation that is good for Q above about 10.
/// </remarks>
public sealed class Resonance
{
    public Resonance(NetworkTopology topology, double? resistanceOhm, double inductanceHenry, double capacitanceFarad)
    {
        Guard.Positive(inductanceHenry);
        Guard.Positive(capacitanceFarad);

        if (resistanceOhm is double resistance)
        {
            Guard.NotNegative(resistance);

            if (resistance == 0 && topology == NetworkTopology.Parallel)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(resistanceOhm), resistance, "R = 0 shorts a parallel circuit. A lossless parallel circuit has no R (null).");
            }
        }
        else if (topology != NetworkTopology.Parallel)
        {
            throw new ArgumentException("Only a parallel circuit can be without R.");
        }

        Topology = topology;
        ResistanceOhm = resistanceOhm;
        InductanceHenry = inductanceHenry;
        CapacitanceFarad = capacitanceFarad;

        if (topology == NetworkTopology.CoilParallelCapacitor && !(ResistanceOhm < CharacteristicOhm))
        {
            throw new ArgumentException("The coil resistance must be smaller than √(L/C), or the circuit does not resonate.");
        }
    }

    public NetworkTopology Topology { get; }

    public double? ResistanceOhm { get; }

    public double InductanceHenry { get; }

    public double CapacitanceFarad { get; }

    public double CharacteristicOhm => Math.Sqrt(InductanceHenry / CapacitanceFarad);

    /// <summary>
    /// The frequency of the undamped circuit, 1 / (2π·√(L·C)).
    /// </summary>
    public double UndampedHz => 1 / (2 * Math.PI * Math.Sqrt(InductanceHenry * CapacitanceFarad));

    /// <summary>
    /// The frequency at which the impedance is real.
    /// </summary>
    public double ResonanceHz
    {
        get
        {
            if (Topology != NetworkTopology.CoilParallelCapacitor)
            {
                return UndampedHz;
            }

            double damping = ResistanceOhm!.Value / InductanceHenry;
            return Math.Sqrt(1 / (InductanceHenry * CapacitanceFarad) - damping * damping) / (2 * Math.PI);
        }
    }

    public double QualityFactor => Topology switch
    {
        NetworkTopology.Series => CharacteristicOhm / ResistanceOhm!.Value,
        NetworkTopology.Parallel => (ResistanceOhm ?? double.PositiveInfinity) / CharacteristicOhm,
        _ => 2 * Math.PI * ResonanceHz * InductanceHenry / ResistanceOhm!.Value,
    };

    public double BandwidthHz => ResonanceHz / QualityFactor;

    /// <summary>
    /// f₁ = f₀² / f₂, because f₁·f₂ = f₀². The direct form f₀·(√(1 + 1/(4Q²)) − 1/(2Q)) cancels for a small Q.
    /// </summary>
    public double LowerCornerHz => ResonanceHz * (ResonanceHz / UpperCornerHz);

    /// <summary>
    /// f₂ = f₀·(√(1 + 4Q²) + 1) / (2Q), the same as f₀·(√(1 + 1/(4Q²)) + 1/(2Q)) without an overflow for a small Q.
    /// A lossless circuit (Q = ∞) has f₁ = f₂ = f₀.
    /// </summary>
    public double UpperCornerHz => double.IsPositiveInfinity(QualityFactor)
        ? ResonanceHz
        : ResonanceHz * ((double.Hypot(1, 2 * QualityFactor) + 1) / (2 * QualityFactor));

    /// <summary>
    /// The real impedance at resonance: R for series and parallel RLC, L/(R·C) for the coil parallel to C.
    /// </summary>
    public double ResonanceImpedanceOhm => Topology switch
    {
        NetworkTopology.Series => ResistanceOhm!.Value,
        NetworkTopology.Parallel => ResistanceOhm ?? double.PositiveInfinity,
        _ => InductanceHenry / (ResistanceOhm!.Value * CapacitanceFarad),
    };

    public AcNetwork Network => new(Topology, ResistanceOhm, InductanceHenry, CapacitanceFarad);

    /// <summary>
    /// The capacitance that makes the circuit resonate at f₀ with the inductance L.
    /// Series and parallel RLC need C = 1/(ω₀²·L). For the coil circuit, 1/(L·C) = ω₀² + R²/L² gives C = L/((ω₀·L)² + R²),
    /// and that C always keeps R below √(L/C), so the circuit resonates.
    /// </summary>
    public static double CapacitanceFor(NetworkTopology topology, double? resistanceOhm, double inductanceHenry, double resonanceHz)
    {
        Guard.Positive(inductanceHenry);
        Guard.Positive(resonanceHz);

        double resistance = CoilResistance(topology, resistanceOhm);
        double magnitude = double.Hypot(2 * Math.PI * resonanceHz * inductanceHenry, resistance);

        // Divided twice instead of by the square, so a large ω₀·L does not overflow.
        return inductanceHenry / magnitude / magnitude;
    }

    /// <summary>
    /// The inductance that makes the circuit resonate at f₀ with the capacitance C.
    /// Series and parallel RLC need L = 1/(ω₀²·C). For the coil circuit, ω₀ follows from
    /// X_L² − X_L·X_C + R² = 0 with X_L = ω₀·L and X_C = 1/(ω₀·C). Of its two roots, the card takes
    /// X_L = X_C/2 + √(X_C²/4 − R²), which becomes the lossless 1/(ω₀²·C) for R = 0. The other root is a coil
    /// with a very low Q. A coil resistance above X_C/2 gives no real root, so no coil reaches f₀ with this C.
    /// </summary>
    public static double InductanceFor(NetworkTopology topology, double? resistanceOhm, double capacitanceFarad, double resonanceHz)
    {
        Guard.Positive(capacitanceFarad);
        Guard.Positive(resonanceHz);

        double omega = 2 * Math.PI * resonanceHz;
        double resistance = CoilResistance(topology, resistanceOhm);
        double halfCapacitive = 1 / (2 * omega * capacitanceFarad);

        if (resistance > halfCapacitive)
        {
            throw new ArgumentOutOfRangeException(
                nameof(resistanceOhm), resistance, "The coil resistance must be at most 1/(2·ω₀·C), or no coil resonates at f₀ with this C.");
        }

        // √((a − R)·(a + R)) instead of √(a² − R²), so neither square overflows.
        double inductive = halfCapacitive + Math.Sqrt((halfCapacitive - resistance) * (halfCapacitive + resistance));
        return inductive / omega;
    }

    /// <summary>
    /// The largest coil resistance with which a coil parallel to C can still resonate at f₀: R = 1/(2·ω₀·C).
    /// </summary>
    public static double LargestCoilResistanceOhm(double capacitanceFarad, double resonanceHz)
    {
        Guard.Positive(capacitanceFarad);
        Guard.Positive(resonanceHz);

        return 1 / (2 * 2 * Math.PI * resonanceHz * capacitanceFarad);
    }

    /// <summary>
    /// Only the coil circuit moves f₀ with R. Series and parallel RLC resonate at 1/(2π·√(L·C)) for any R.
    /// </summary>
    private static double CoilResistance(NetworkTopology topology, double? resistanceOhm)
    {
        if (topology != NetworkTopology.CoilParallelCapacitor)
        {
            return 0;
        }

        double resistance = resistanceOhm ?? throw new ArgumentException("The coil circuit needs the coil resistance R.");
        Guard.NotNegative(resistance);
        return resistance;
    }
}

using System.Numerics;

namespace EeCalc.Core;

/// <summary>
/// A real two-winding transformer described by its rated data: the rated power S_r, the rated voltages (line to line
/// for three-phase), the short-circuit impedance u_k and the load losses P_k at rated current, and the no-load losses P₀.
/// </summary>
/// <remarks>
/// The short-circuit test gives the series impedance of the simplified equivalent circuit, referred to either side:
/// Z_k = u_k·U_r²/S_r, R_k = P_k·U_r²/S_r², X_k = √(Z_k² − R_k²), per phase of the equivalent star for three-phase.
/// The parallel branch (P₀ and the no-load current) only adds the no-load losses, which do not depend on the load.
/// The voltage at the load follows from the exact phasor equation U₂₀ = U₂ + Z_k·I with the no-load voltage
/// U₂₀ = U_2r. With the load factor β = I/I_r, u_r = P_k/S_r and u_x = √(u_k² − u_r²), the relative drop is
/// 1 − (√(1 − b²) − a) with a = β·(u_r·cos φ + u_x·sin φ) and b = β·(u_x·cos φ − u_r·sin φ).
/// IEC 60076-1 gives the same to second order as a + b²/2, in percent a + b²/200.
/// The short-circuit current at the secondary terminals follows IEC 60909-0 without the correction factor K_T:
/// I_k = c·U_r / (√3·|Z_Q + Z_k|), with the supply impedance Z_Q = c·U_r²/S_kQ and, as IEC 60909-0 allows when R_Q
/// is not known, X_Q = 0.995·Z_Q and R_Q = 0.1·X_Q. The rated voltage stands for the nominal voltage of the system.
/// </remarks>
public sealed class Transformer
{
    public Transformer(
        PhaseSystem system,
        double ratedVoltAmpere,
        double primaryVolt,
        double secondaryVolt,
        double shortCircuitPercent,
        double loadLossWatt,
        double noLoadLossWatt)
    {
        Guard.Positive(ratedVoltAmpere);
        Guard.Positive(primaryVolt);
        Guard.Positive(secondaryVolt);
        Guard.Positive(shortCircuitPercent);
        Guard.NotNegative(loadLossWatt);
        Guard.NotNegative(noLoadLossWatt);

        if (shortCircuitPercent >= 100)
        {
            throw new ArgumentOutOfRangeException(nameof(shortCircuitPercent), shortCircuitPercent, "u_k must be below 100 %.");
        }

        System = system;
        RatedVoltAmpere = ratedVoltAmpere;
        PrimaryVolt = primaryVolt;
        SecondaryVolt = secondaryVolt;
        ShortCircuitPercent = shortCircuitPercent;
        LoadLossWatt = loadLossWatt;
        NoLoadLossWatt = noLoadLossWatt;

        if (ResistivePercent > ShortCircuitPercent)
        {
            throw new ArgumentException("The load losses are too high for u_k: P_k / S_r must not exceed u_k.");
        }
    }

    public PhaseSystem System { get; }

    public double RatedVoltAmpere { get; }

    public double PrimaryVolt { get; }

    public double SecondaryVolt { get; }

    public double ShortCircuitPercent { get; }

    public double LoadLossWatt { get; }

    public double NoLoadLossWatt { get; }

    public double Ratio => PrimaryVolt / SecondaryVolt;

    /// <summary>
    /// A load impedance on the secondary side as the primary side sees it, Z₁ = ü²·Z₂, like for an ideal transformer.
    /// For three-phase, both are per phase of the equivalent star.
    /// </summary>
    public double PrimaryOhm(double secondaryOhm)
    {
        Guard.Positive(secondaryOhm);
        return Ratio * Ratio * secondaryOhm;
    }

    public double PrimaryRatedAmpere => AcPower.Current(System, RatedVoltAmpere, PrimaryVolt);

    public double SecondaryRatedAmpere => AcPower.Current(System, RatedVoltAmpere, SecondaryVolt);

    /// <summary>
    /// u_r = P_k / S_r in percent, the resistive part of u_k.
    /// </summary>
    public double ResistivePercent => LoadLossWatt / RatedVoltAmpere * 100;

    /// <summary>
    /// u_x = √(u_k² − u_r²) in percent, the reactive part of u_k.
    /// </summary>
    public double ReactivePercent => Math.Sqrt(ShortCircuitPercent * ShortCircuitPercent - ResistivePercent * ResistivePercent);

    /// <summary>
    /// Z_k, R_k or X_k in Ω referred to the side with the voltage U: the percentage times U²/S_r.
    /// </summary>
    public double ReferredOhm(double percent, double ratedVolt) => percent / 100 * ratedVolt * ratedVolt / RatedVoltAmpere;

    /// <summary>
    /// The steady short-circuit current behind an ideal supply: I_k = I_r / u_k.
    /// </summary>
    public double ShortCircuitCurrent(double ratedAmpere) => ratedAmpere * 100 / ShortCircuitPercent;

    /// <summary>
    /// The series impedance R_k + jX_k per phase of the equivalent star, referred to the side with the voltage U.
    /// </summary>
    public Complex ShortCircuitImpedance(double ratedVolt) =>
        new(ReferredOhm(ResistivePercent, ratedVolt), ReferredOhm(ReactivePercent, ratedVolt));

    /// <summary>
    /// The impedance of the supply on the primary side, referred to the side with the voltage U: Z_Q = c·U²/S_kQ,
    /// split as IEC 60909-0 allows when R_Q is not known: X_Q = 0.995·Z_Q and R_Q = 0.1·X_Q.
    /// </summary>
    public static Complex SupplyImpedance(double ratedVolt, double voltageFactor, double supplyShortCircuitVoltAmpere)
    {
        Guard.Positive(ratedVolt);
        Guard.Positive(voltageFactor);
        Guard.Positive(supplyShortCircuitVoltAmpere);

        double reactance = 0.995 * voltageFactor * ratedVolt * ratedVolt / supplyShortCircuitVoltAmpere;
        return new Complex(0.1 * reactance, reactance);
    }

    /// <summary>
    /// The current of a bolted fault at the secondary terminals, on the side with the voltage U:
    /// I_k = c·U / (√3·|Z_Q + Z_k|) for three-phase and c·U / |Z_Q + Z_k| for single-phase. Without a supply power,
    /// the supply is stiff (Z_Q = 0), and with c = 1 this is I_r / u_k. The correction factor K_T of IEC 60909-0 is left out.
    /// </summary>
    public double ShortCircuitAmpere(double ratedVolt, double voltageFactor, double? supplyShortCircuitVoltAmpere)
    {
        Guard.Positive(ratedVolt);
        Guard.Positive(voltageFactor);

        Complex supply = supplyShortCircuitVoltAmpere is double power
            ? SupplyImpedance(ratedVolt, voltageFactor, power)
            : Complex.Zero;

        double phaseFactor = System == PhaseSystem.ThreePhase ? Math.Sqrt(3) : 1;
        return voltageFactor * ratedVolt / (phaseFactor * (supply + ShortCircuitImpedance(ratedVolt)).Magnitude);
    }

    /// <summary>
    /// The load factor β = S₂ / S_r of a load given by its apparent power.
    /// </summary>
    public double LoadFactorFromPower(double loadVoltAmpere)
    {
        Guard.NotNegative(loadVoltAmpere);
        return loadVoltAmpere / RatedVoltAmpere;
    }

    /// <summary>
    /// The load factor β = I₂ / I_2r of a load given by its secondary current.
    /// </summary>
    public double LoadFactorFromCurrent(double secondaryAmpere)
    {
        Guard.NotNegative(secondaryAmpere);
        return secondaryAmpere / SecondaryRatedAmpere;
    }

    /// <summary>
    /// The drop of the secondary voltage in percent of U_2r at the load factor β = I/I_r and cos φ.
    /// Negative means a rise, which a capacitive load can cause.
    /// </summary>
    public double VoltageDropPercent(double loadFactor, double powerFactor, Reactivity reactivity)
    {
        Guard.NotNegative(loadFactor);
        AcPower.GuardPowerFactor(powerFactor);

        double resistive = ResistivePercent / 100;
        double reactive = ReactivePercent / 100;
        double sine = Math.Sqrt(1 - powerFactor * powerFactor) * (reactivity == Reactivity.Inductive ? 1 : -1);

        double inPhase = loadFactor * (resistive * powerFactor + reactive * sine);
        double quadrature = loadFactor * (reactive * powerFactor - resistive * sine);

        if (quadrature * quadrature >= 1)
        {
            throw new ArgumentOutOfRangeException(nameof(loadFactor), loadFactor, "The load is far beyond what the transformer can supply.");
        }

        double loadVoltage = Math.Sqrt(1 - quadrature * quadrature) - inPhase;

        if (loadVoltage <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(loadFactor), loadFactor, "The load is far beyond what the transformer can supply.");
        }

        return (1 - loadVoltage) * 100;
    }

    /// <summary>
    /// η = P₂ / (P₂ + P₀ + β²·P_k), with P₂ = β·S_r·cos φ.
    /// </summary>
    public double Efficiency(double loadFactor, double powerFactor)
    {
        Guard.Positive(loadFactor);
        AcPower.GuardPowerFactor(powerFactor);

        double output = loadFactor * RatedVoltAmpere * powerFactor;
        return output / (output + NoLoadLossWatt + loadFactor * loadFactor * LoadLossWatt);
    }

    /// <summary>
    /// The efficiency is highest where the load losses equal the no-load losses: β = √(P₀ / P_k).
    /// </summary>
    public double LoadFactorOfMaximumEfficiency => LoadLossWatt > 0 ? Math.Sqrt(NoLoadLossWatt / LoadLossWatt) : double.PositiveInfinity;

    /// <summary>
    /// P₀ + β²·P_k. A negative β would give the same loss as a positive one and hide an input error.
    /// </summary>
    public double TotalLossWatt(double loadFactor)
    {
        Guard.NotNegative(loadFactor);
        return NoLoadLossWatt + loadFactor * loadFactor * LoadLossWatt;
    }
}

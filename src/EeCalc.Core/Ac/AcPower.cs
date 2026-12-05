namespace EeCalc.Core;

public enum PhaseSystem
{
    SinglePhase,

    /// <summary>
    /// A balanced three-phase system. Its voltage is the voltage between two lines.
    /// </summary>
    ThreePhase,
}

/// <summary>
/// Whether the current lags the voltage (inductive, Q &gt; 0) or leads it (capacitive, Q &lt; 0).
/// </summary>
public enum Reactivity
{
    Inductive,
    Capacitive,
}

/// <summary>
/// Active, reactive and apparent power of a load with consumer reference arrows. Q is positive for an inductive load.
/// </summary>
public readonly record struct PowerTriangle(double ActiveWatt, double ReactiveVar)
{
    public double ApparentVoltAmpere => Math.Sqrt(ActiveWatt * ActiveWatt + ReactiveVar * ReactiveVar);

    /// <summary>
    /// cos φ = P / S, without a sign. Whether it is inductive or capacitive shows in the sign of Q.
    /// </summary>
    public double PowerFactor => ActiveWatt / ApparentVoltAmpere;

    /// <summary>
    /// φ = φ_u − φ_i, positive for an inductive load.
    /// </summary>
    public double AngleDegree => Phasor.ToDegree(Math.Atan2(ReactiveVar, ActiveWatt));

    public static PowerTriangle FromActivePower(double activeWatt, double powerFactor, Reactivity reactivity)
    {
        Guard.Positive(activeWatt);
        AcPower.GuardPowerFactor(powerFactor);

        double reactive = activeWatt * Math.Tan(Math.Acos(powerFactor));
        return new PowerTriangle(activeWatt, reactivity == Reactivity.Inductive ? reactive : -reactive);
    }

    public static PowerTriangle FromApparentPower(double apparentVoltAmpere, double powerFactor, Reactivity reactivity)
    {
        Guard.Positive(apparentVoltAmpere);
        AcPower.GuardPowerFactor(powerFactor);

        double reactive = apparentVoltAmpere * Math.Sin(Math.Acos(powerFactor));
        return new PowerTriangle(apparentVoltAmpere * powerFactor, reactivity == Reactivity.Inductive ? reactive : -reactive);
    }
}

/// <summary>
/// Power in single-phase and balanced three-phase AC systems, and the capacitors that correct the power factor.
/// </summary>
/// <remarks>
/// S = U·I for single-phase and S = √3·U·I for three-phase, with the line-to-line voltage U and the line current I.
/// A capacitor bank takes the reactive power Q_C = P·(tan φ₁ − tan φ₂) off the supply, so the current falls while the
/// active power stays the same. Its capacitance follows from Q_C = U_C²·ω·C for each capacitor. Single-phase
/// gives C = Q_C / (ω·U²). Three-phase gives C = Q_C / (3·ω·U²) per capacitor in delta and C = Q_C / (ω·U²) per
/// capacitor in star. That is three times as large, because each capacitor in star only sees U/√3.
/// </remarks>
public static class AcPower
{
    public static double ApparentPower(PhaseSystem system, double voltageVolt, double currentAmpere)
    {
        Guard.Positive(voltageVolt);
        Guard.Positive(currentAmpere);

        return Checked(PhaseFactor(system) * voltageVolt * currentAmpere);
    }

    public static double Current(PhaseSystem system, double apparentVoltAmpere, double voltageVolt)
    {
        Guard.NotNegative(apparentVoltAmpere);
        Guard.Positive(voltageVolt);

        return apparentVoltAmpere / (PhaseFactor(system) * voltageVolt);
    }

    /// <summary>
    /// The reactive power a compensation must deliver to reach the target power factor, Q_C = Q₁ − Q₂.
    /// Positive means capacitors, negative means a reactor is needed, for example for a capacitive load.
    /// </summary>
    public static double CompensationVar(PowerTriangle load, double targetPowerFactor, Reactivity targetReactivity)
    {
        PowerTriangle target = PowerTriangle.FromActivePower(load.ActiveWatt, targetPowerFactor, targetReactivity);
        return load.ReactiveVar - target.ReactiveVar;
    }

    /// <summary>
    /// The capacitance of each capacitor of the bank. <paramref name="connection"/> only matters for three-phase.
    /// </summary>
    public static double CompensationCapacitanceFarad(
        PhaseSystem system, ThreePhaseConnection connection, double compensationVar, double voltageVolt, double frequencyHz)
    {
        Guard.Positive(compensationVar);
        Guard.Positive(voltageVolt);
        Guard.Positive(frequencyHz);

        double omega = 2 * Math.PI * frequencyHz;
        double perCapacitorVar = system == PhaseSystem.SinglePhase ? compensationVar : compensationVar / 3;
        double capacitorVolt = system == PhaseSystem.ThreePhase && connection == ThreePhaseConnection.Star
            ? voltageVolt / Math.Sqrt(3)
            : voltageVolt;

        return Checked(perCapacitorVar / (omega * capacitorVolt * capacitorVolt));
    }

    internal static void GuardPowerFactor(double powerFactor)
    {
        if (!(powerFactor > 0 && powerFactor <= 1))
        {
            throw new ArgumentOutOfRangeException(nameof(powerFactor), powerFactor, "cos φ must be greater than 0 and at most 1.");
        }
    }

    private static double PhaseFactor(PhaseSystem system) => system == PhaseSystem.ThreePhase ? Math.Sqrt(3) : 1;

    private static double Checked(double value)
    {
        Guard.Positive(value);
        return value;
    }
}

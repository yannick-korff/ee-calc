using System.Numerics;

namespace EeCalc.Core;

public enum UnbalancedConnection
{
    /// <summary>
    /// Star with the star point connected to the neutral of the supply (four wires).
    /// </summary>
    StarWithNeutral,

    /// <summary>
    /// Star without neutral (three wires). The star point floats.
    /// </summary>
    StarWithoutNeutral,

    Delta,
}

/// <summary>
/// Three different impedances on a symmetric three-phase supply. An impedance of null is an open circuit, for example
/// a blown fuse or a missing load.
/// </summary>
/// <remarks>
/// With an ideal neutral, each impedance sees its line-to-neutral voltage, and the neutral carries I_N = I₁ + I₂ + I₃
/// back. Without neutral, the star point moves to U_N'N = ΣU_kN·Y_k / ΣY_k (Millman's theorem), and each impedance sees
/// U_kN − U_N'N. A neutral with the impedance Z_N adds its admittance Y_N = 1/Z_N to the denominator, so it lies between
/// both cases: Y_N → ∞ is the ideal neutral and Y_N = 0 is no neutral. In delta, each impedance sees its line-to-line
/// voltage, and the line currents follow from Kirchhoff's current law at the corners: I₁ = I₁₂ − I₃₁ and so on.
/// The supply is ideal, so it has no internal impedance.
/// </remarks>
public sealed class UnbalancedLoad
{
    /// <param name="neutralImpedance">
    /// The impedance of the neutral conductor, only for <see cref="UnbalancedConnection.StarWithNeutral"/>.
    /// Null or zero is an ideal neutral.
    /// </param>
    public UnbalancedLoad(
        double lineVolt, IReadOnlyList<Complex?> impedances, UnbalancedConnection connection, Complex? neutralImpedance = null)
    {
        Guard.Positive(lineVolt);

        if (impedances.Count != 3)
        {
            throw new ArgumentException("Three impedances are needed.", nameof(impedances));
        }

        foreach (Complex? impedance in impedances)
        {
            if (impedance is Complex value && (!Phasor.IsFinite(value) || value.Magnitude == 0 || value.Real < 0))
            {
                throw new ArgumentOutOfRangeException(nameof(impedances), "Each impedance must be finite, not zero and passive (R ≥ 0).");
            }
        }

        if (neutralImpedance is Complex neutral)
        {
            if (!Phasor.IsFinite(neutral) || neutral.Real < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(neutralImpedance), "The neutral impedance must be finite and passive (R ≥ 0).");
            }

            if (connection != UnbalancedConnection.StarWithNeutral)
            {
                throw new ArgumentException("A neutral impedance needs the star with neutral.", nameof(neutralImpedance));
            }
        }

        LineVolt = lineVolt;
        Impedances = impedances;
        Connection = connection;
        NeutralImpedance = neutralImpedance is Complex given && given != Complex.Zero ? given : null;

        Calculate();
    }

    public double LineVolt { get; }

    public IReadOnlyList<Complex?> Impedances { get; }

    public UnbalancedConnection Connection { get; }

    /// <summary>
    /// The impedance of the neutral conductor. Null for an ideal neutral and for the connections without neutral.
    /// </summary>
    public Complex? NeutralImpedance { get; }

    /// <summary>
    /// The voltages across the three impedances: U_1N', U_2N', U_3N' for star and U_12, U_23, U_31 for delta.
    /// </summary>
    public Complex[] LoadVoltages { get; private set; } = [];

    /// <summary>
    /// The currents through the three impedances, in the direction of their voltages.
    /// </summary>
    public Complex[] LoadCurrents { get; private set; } = [];

    /// <summary>
    /// The currents in the lines L1, L2 and L3, flowing from the supply to the load.
    /// </summary>
    public Complex[] LineCurrents { get; private set; } = [];

    /// <summary>
    /// The current in the neutral, flowing back to the supply. Zero without a neutral conductor.
    /// </summary>
    public Complex NeutralCurrent { get; private set; }

    /// <summary>
    /// The voltage of the star point of the load against the neutral of the supply.
    /// Zero with an ideal neutral and in delta.
    /// </summary>
    public Complex StarPointShift { get; private set; }

    /// <summary>
    /// S_N = |I_N|²·Z_N, the power lost in the neutral conductor. Zero with an ideal neutral.
    /// </summary>
    public Complex NeutralPower => NeutralImpedance is Complex value
        ? NeutralCurrent.Magnitude * NeutralCurrent.Magnitude * value
        : Complex.Zero;

    /// <summary>
    /// S_k = |I_k|²·Z_k of each impedance, which is U_k·I_k* without its rounding: an inductor gets exactly P = 0,
    /// also near a resonance where U_k·I_k* would lose its digits. An open phase takes no power.
    /// </summary>
    public Complex[] PhasePowers => Impedances
        .Zip(LoadCurrents, (impedance, current) => impedance is Complex value ? current.Magnitude * current.Magnitude * value : Complex.Zero)
        .ToArray();

    public Complex TotalPower => PhasePowers.Aggregate(Complex.Zero, (sum, power) => sum + power);

    private void Calculate()
    {
        Complex[] phaseVoltages = ThreePhaseSupply.PhaseVoltages(LineVolt);
        Complex[] admittances = Impedances.Select(impedance => impedance is Complex value ? 1 / value : Complex.Zero).ToArray();

        switch (Connection)
        {
            case UnbalancedConnection.StarWithNeutral when NeutralImpedance is null:
                LoadVoltages = phaseVoltages;
                LoadCurrents = Multiply(LoadVoltages, admittances);
                LineCurrents = LoadCurrents;
                NeutralCurrent = LineCurrents[0] + LineCurrents[1] + LineCurrents[2];
                break;

            case UnbalancedConnection.StarWithNeutral:
                ShiftStarPoint(phaseVoltages, admittances, 1 / NeutralImpedance!.Value);
                NeutralCurrent = LineCurrents[0] + LineCurrents[1] + LineCurrents[2];
                break;

            case UnbalancedConnection.StarWithoutNeutral:
                ShiftStarPoint(phaseVoltages, admittances, Complex.Zero);
                break;

            default:
                LoadVoltages = ThreePhaseSupply.LineVoltages(LineVolt);
                LoadCurrents = Multiply(LoadVoltages, admittances);
                LineCurrents =
                [
                    LoadCurrents[0] - LoadCurrents[2],
                    LoadCurrents[1] - LoadCurrents[0],
                    LoadCurrents[2] - LoadCurrents[1],
                ];
                break;
        }
    }

    /// <summary>
    /// Millman's theorem with the neutral admittance Y_N, which is zero without a neutral conductor:
    /// U_N'N = ΣU_kN·Y_k / (ΣY_k + Y_N).
    /// </summary>
    private void ShiftStarPoint(Complex[] phaseVoltages, Complex[] admittances, Complex neutralAdmittance)
    {
        Complex admittanceSum = admittances[0] + admittances[1] + admittances[2] + neutralAdmittance;
        double largestAdmittance = Math.Max(admittances.Max(admittance => admittance.Magnitude), neutralAdmittance.Magnitude);

        // An inductor and a capacitor with equal admittances can cancel, and the star point would move to infinity.
        if (largestAdmittance > 0 && admittanceSum.Magnitude < largestAdmittance * 1e-12)
        {
            throw new ArgumentException("The admittances add up to zero, so the star point shifts without limit (resonance).");
        }

        // With a single impedance and no neutral, the formula puts the star point on its line, so no current flows,
        // as it should. Without any impedance, the star point is not defined and is left at the neutral.
        StarPointShift = admittanceSum == Complex.Zero
            ? Complex.Zero
            : (phaseVoltages[0] * admittances[0] + phaseVoltages[1] * admittances[1] + phaseVoltages[2] * admittances[2]) / admittanceSum;

        LoadVoltages = phaseVoltages.Select(voltage => voltage - StarPointShift).ToArray();
        LoadCurrents = Multiply(LoadVoltages, admittances);
        LineCurrents = LoadCurrents;
    }

    private static Complex[] Multiply(Complex[] voltages, Complex[] admittances)
    {
        return voltages.Zip(admittances, (voltage, admittance) => voltage * admittance).ToArray();
    }
}

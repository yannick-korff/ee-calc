using System.Numerics;

namespace EeCalc.Core;

/// <summary>
/// Three equal impedances Z on a symmetric three-phase supply with the line-to-line voltage U.
/// </summary>
/// <remarks>
/// In star, each impedance sees U/√3 and the line current is the phase current. In delta, each impedance sees U,
/// and the line current is √3 times the phase current. The same Z therefore takes three times the power in delta,
/// which is used by the star-delta start of motors. In both cases S = √3·U·I_line = 3·U_ph·I_ph as magnitudes.
/// </remarks>
public sealed class BalancedLoad
{
    public BalancedLoad(double lineVolt, Complex phaseImpedance, ThreePhaseConnection connection)
    {
        Guard.Positive(lineVolt);

        if (!Phasor.IsFinite(phaseImpedance) || phaseImpedance.Magnitude == 0 || phaseImpedance.Real < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(phaseImpedance), "The impedance must be finite, not zero and passive (R ≥ 0).");
        }

        LineVolt = lineVolt;
        PhaseImpedance = phaseImpedance;
        Connection = connection;
    }

    public double LineVolt { get; }

    public Complex PhaseImpedance { get; }

    public ThreePhaseConnection Connection { get; }

    /// <summary>
    /// The voltage across one impedance.
    /// </summary>
    public double PhaseVolt => Connection == ThreePhaseConnection.Star ? LineVolt / Math.Sqrt(3) : LineVolt;

    /// <summary>
    /// The current through one impedance, as a phasor relative to its own voltage.
    /// </summary>
    public Complex PhaseCurrent => PhaseVolt / PhaseImpedance;

    public double LineCurrentAmpere => Connection == ThreePhaseConnection.Star
        ? PhaseCurrent.Magnitude
        : Math.Sqrt(3) * PhaseCurrent.Magnitude;

    /// <summary>
    /// S = 3·U_ph·I_ph*, so P = Re S and Q = Im S, positive for an inductive load.
    /// </summary>
    public Complex ApparentPower => 3 * PhaseVolt * Complex.Conjugate(PhaseCurrent);

    public PowerTriangle Power => new(ApparentPower.Real, ApparentPower.Imaginary);

    /// <summary>
    /// The line currents I_L1, I_L2, I_L3 as phasors, with U_L1N at 0°.
    /// </summary>
    public Complex[] LineCurrents()
    {
        Complex[] phaseVoltages = ThreePhaseSupply.PhaseVoltages(LineVolt);

        // Seen from the lines, a delta of Z behaves like a star of Z/3.
        Complex starImpedance = Connection == ThreePhaseConnection.Star ? PhaseImpedance : PhaseImpedance / 3;
        return phaseVoltages.Select(voltage => voltage / starImpedance).ToArray();
    }

    /// <summary>
    /// The impedance per phase of a load that takes the measured line current with cos φ, in star or in delta.
    /// cos φ = 0 is allowed and gives a pure reactance, for example a reactor or a capacitor bank.
    /// </summary>
    public static Complex ImpedanceFromMeasurement(
        double lineVolt, double lineAmpere, double powerFactor, Reactivity reactivity, ThreePhaseConnection connection)
    {
        Guard.Positive(lineVolt);
        Guard.Positive(lineAmpere);

        if (!(powerFactor >= 0 && powerFactor <= 1))
        {
            throw new ArgumentOutOfRangeException(nameof(powerFactor), powerFactor, "cos φ must be from 0 to 1.");
        }

        double sign = reactivity == Reactivity.Inductive ? 1 : -1;
        double starMagnitude = lineVolt / Math.Sqrt(3) / lineAmpere;
        double magnitude = connection == ThreePhaseConnection.Star ? starMagnitude : 3 * starMagnitude;

        // cos(π/2) is 6e-17 in floating point, which would give a pure reactance a tiny resistance and a power of pW.
        return powerFactor == 0
            ? new Complex(0, sign * magnitude)
            : Complex.FromPolarCoordinates(magnitude, sign * Math.Acos(powerFactor));
    }

    /// <summary>
    /// The impedance per phase of a load that takes the active power P with cos φ, in star or in delta.
    /// The line current is I = P / (√3·U·cos φ), so cos φ must be greater than 0.
    /// </summary>
    public static Complex ImpedanceFromPower(
        double lineVolt, double activeWatt, double powerFactor, Reactivity reactivity, ThreePhaseConnection connection)
    {
        Guard.Positive(lineVolt);
        Guard.Positive(activeWatt);
        AcPower.GuardPowerFactor(powerFactor);

        double lineAmpere = activeWatt / (Math.Sqrt(3) * lineVolt * powerFactor);
        return ImpedanceFromMeasurement(lineVolt, lineAmpere, powerFactor, reactivity, connection);
    }
}

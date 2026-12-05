using System.Numerics;

namespace EeCalc.Core;

/// <summary>
/// How three loads or three windings are connected: in star (Y), each between a line and the star point,
/// or in delta (Δ), each between two lines.
/// </summary>
public enum ThreePhaseConnection
{
    Star,
    Delta,
}

/// <summary>
/// The voltages of a symmetric three-phase supply with the phase sequence L1, L2, L3.
/// U_L1N has the angle 0°, U_L2N lags by 120° and U_L3N by 240° (= +120°).
/// </summary>
public static class ThreePhaseSupply
{
    /// <summary>
    /// The line-to-neutral voltages U_L1N, U_L2N and U_L3N for the line-to-line voltage U, each U/√3.
    /// </summary>
    public static Complex[] PhaseVoltages(double lineVolt)
    {
        Guard.Positive(lineVolt);

        double phaseVolt = lineVolt / Math.Sqrt(3);
        return [Phasor.FromPolar(phaseVolt, 0), Phasor.FromPolar(phaseVolt, -120), Phasor.FromPolar(phaseVolt, 120)];
    }

    /// <summary>
    /// The line-to-line voltages U_12, U_23 and U_31. U_12 leads U_L1N by 30°.
    /// </summary>
    public static Complex[] LineVoltages(double lineVolt)
    {
        Complex[] phase = PhaseVoltages(lineVolt);
        return [phase[0] - phase[1], phase[1] - phase[2], phase[2] - phase[0]];
    }
}

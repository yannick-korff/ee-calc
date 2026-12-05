namespace EeCalc.Core;

/// <summary>
/// The two quantities that are known. The other two follow from U = R·I and P = U·I.
/// </summary>
public enum OhmsLawInputs
{
    VoltageCurrent,
    VoltageResistance,
    VoltagePower,
    CurrentResistance,
    CurrentPower,
    ResistancePower,
}

/// <summary>
/// Voltage, current, resistance and power of one resistor.
/// </summary>
public readonly record struct OhmsLawResult(double VoltageVolt, double CurrentAmpere, double ResistanceOhm, double PowerWatt)
{
    public double ConductanceSiemens => 1 / ResistanceOhm;
}

/// <summary>
/// Ohm's law with the power: U = R·I, P = U·I = I²·R = U²/R. All four values are magnitudes,
/// so every input must be greater than zero.
/// </summary>
public static class OhmsLaw
{
    public static OhmsLawResult Solve(OhmsLawInputs inputs, double first, double second)
    {
        Guard.Positive(first);
        Guard.Positive(second);

        OhmsLawResult result = inputs switch
        {
            OhmsLawInputs.VoltageCurrent => new(first, second, first / second, first * second),
            OhmsLawInputs.VoltageResistance => new(first, first / second, second, first * first / second),
            OhmsLawInputs.VoltagePower => new(first, second / first, first * first / second, second),
            OhmsLawInputs.CurrentResistance => new(first * second, first, second, first * first * second),
            OhmsLawInputs.CurrentPower => new(second / first, first, second / (first * first), second),
            OhmsLawInputs.ResistancePower => new(Math.Sqrt(first * second), Math.Sqrt(second / first), first, second),
            _ => throw new ArgumentOutOfRangeException(nameof(inputs), inputs, "Unknown pair of inputs."),
        };

        // Extreme inputs like 1e200 V and 1e-200 A overflow or vanish in the other quantities.
        Guard.Positive(result.VoltageVolt);
        Guard.Positive(result.CurrentAmpere);
        Guard.Positive(result.ResistanceOhm);
        Guard.Positive(result.PowerWatt);

        return result;
    }
}

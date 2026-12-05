namespace EeCalc.Core;

/// <summary>
/// Induced voltages and the force on a current-carrying conductor. For the motional voltage, the conductor is
/// perpendicular to its motion and to the flux density, and α is the angle between the motion and the flux density.
/// For the force, α is the angle between the conductor and the flux density. Without an angle, α = 90°.
/// </summary>
public static class Induction
{
    /// <summary>
    /// The RMS voltage of a winding in a sinusoidal flux with the peak flux density B̂, the transformer equation:
    /// U = 2π/√2 · f · N · B̂ · A ≈ 4.44 · f · N · B̂ · A.
    /// </summary>
    public static double SinusoidalFluxRmsVolt(double frequencyHz, int turns, double peakFluxDensityTesla, double areaSquareMeter)
    {
        Guard.Positive(frequencyHz);
        MagneticField.GuardTurns(turns);
        Guard.Positive(peakFluxDensityTesla);
        Guard.Positive(areaSquareMeter);

        return Checked(TransformerFactor * frequencyHz * turns * peakFluxDensityTesla * areaSquareMeter);
    }

    /// <summary>
    /// The turns needed for an RMS voltage: N = U / (4.44·f·B̂·A), not yet rounded.
    /// </summary>
    public static double TurnsForRmsVolt(double rmsVolt, double frequencyHz, double peakFluxDensityTesla, double areaSquareMeter)
    {
        Guard.Positive(rmsVolt);
        Guard.Positive(frequencyHz);
        Guard.Positive(peakFluxDensityTesla);
        Guard.Positive(areaSquareMeter);

        return Checked(rmsVolt / (TransformerFactor * frequencyHz * peakFluxDensityTesla * areaSquareMeter));
    }

    /// <summary>
    /// 2π/√2 = 4.443, the factor between f·N·B̂·A and the RMS voltage of a sine.
    /// </summary>
    public static readonly double TransformerFactor = 2 * Math.PI / Math.Sqrt(2);

    /// <summary>
    /// A conductor of the length l that moves with the speed v through the flux density B: u = B·l·v·sin α,
    /// with the angle α between the motion and the flux density.
    /// </summary>
    public static double MovingConductorVolt(double fluxDensityTesla, double lengthMeter, double speedMeterPerSecond, double angleDegree = 90)
    {
        Guard.Finite(fluxDensityTesla);
        Guard.Positive(lengthMeter);
        Guard.Finite(speedMeterPerSecond);

        return Checked(fluxDensityTesla * lengthMeter * speedMeterPerSecond * SineOfAngle(angleDegree));
    }

    /// <summary>
    /// The peak voltage of a coil with the area A that turns in a uniform flux density: û = N·B·A·ω,
    /// with ω = 2π·n / 60 for the speed n in revolutions per minute.
    /// </summary>
    public static double RotatingCoilPeakVolt(int turns, double fluxDensityTesla, double areaSquareMeter, double revolutionsPerMinute)
    {
        MagneticField.GuardTurns(turns);
        Guard.Positive(fluxDensityTesla);
        Guard.Positive(areaSquareMeter);
        Guard.Positive(revolutionsPerMinute);

        return Checked(turns * fluxDensityTesla * areaSquareMeter * 2 * Math.PI * revolutionsPerMinute / 60);
    }

    /// <summary>
    /// The mean voltage while the flux changes linearly: u = N·ΔΦ / Δt = N·A·ΔB / Δt.
    /// </summary>
    public static double FluxChangeVolt(int turns, double areaSquareMeter, double fluxDensityChangeTesla, double durationSecond)
    {
        MagneticField.GuardTurns(turns);
        Guard.Positive(areaSquareMeter);
        Guard.Finite(fluxDensityChangeTesla);
        Guard.Positive(durationSecond);

        return Checked(turns * areaSquareMeter * fluxDensityChangeTesla / durationSecond);
    }

    /// <summary>
    /// The force on a conductor of the length l that carries the current I in the flux density B: F = B·I·l·sin α,
    /// with the angle α between the conductor and the flux density.
    /// </summary>
    public static double ConductorForceNewton(double fluxDensityTesla, double currentAmpere, double lengthMeter, double angleDegree = 90)
    {
        Guard.Finite(fluxDensityTesla);
        Guard.Finite(currentAmpere);
        Guard.Positive(lengthMeter);

        return Checked(fluxDensityTesla * currentAmpere * lengthMeter * SineOfAngle(angleDegree));
    }

    /// <summary>
    /// sin α for 0° ≤ α ≤ 180°. SinPi gives exactly 1 at 90° and exactly 0 at 0° and 180°, which Math.Sin in radians does not.
    /// </summary>
    private static double SineOfAngle(double angleDegree)
    {
        if (!double.IsFinite(angleDegree) || angleDegree < 0 || angleDegree > 180)
        {
            throw new ArgumentOutOfRangeException(nameof(angleDegree), angleDegree, "The angle must be from 0° to 180°.");
        }

        return double.SinPi(angleDegree / 180);
    }

    private static double Checked(double value)
    {
        Guard.Finite(value);
        return value;
    }
}

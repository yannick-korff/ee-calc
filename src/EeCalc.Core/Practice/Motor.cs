namespace EeCalc.Core;

/// <summary>
/// An electric motor from its nameplate: the rated output P (the mechanical power at the shaft), the voltage, the
/// efficiency η and the power factor cos φ.
/// </summary>
/// <remarks>
/// The motor takes P₁ = P / η from the supply and S = P₁ / cos φ, so I = S / (√3·U) for three-phase and I = S / U
/// for single-phase. The torque is M = P / (2π·n/60). For an induction motor, the synchronous speed is the next
/// n_s = 60·f / p above the rated speed, and the slip is s = (n_s − n) / n_s.
/// </remarks>
public sealed class Motor
{
    public Motor(PhaseSystem system, double outputWatt, double voltageVolt, double efficiency, double powerFactor)
    {
        Guard.Positive(outputWatt);
        Guard.Positive(voltageVolt);

        if (!(efficiency > 0 && efficiency <= 1))
        {
            throw new ArgumentOutOfRangeException(nameof(efficiency), efficiency, "The efficiency must lie above 0 and at most 1.");
        }

        if (!(powerFactor > 0 && powerFactor <= 1))
        {
            throw new ArgumentOutOfRangeException(nameof(powerFactor), powerFactor, "The power factor must lie above 0 and at most 1.");
        }

        System = system;
        OutputWatt = outputWatt;
        VoltageVolt = voltageVolt;
        Efficiency = efficiency;
        PowerFactor = powerFactor;
    }

    public PhaseSystem System { get; }

    public double OutputWatt { get; }

    public double VoltageVolt { get; }

    public double Efficiency { get; }

    public double PowerFactor { get; }

    public double InputWatt => OutputWatt / Efficiency;

    public double LossWatt => InputWatt - OutputWatt;

    public double ApparentVoltAmpere => InputWatt / PowerFactor;

    /// <summary>
    /// Q = P₁·tan φ, written so that cos φ = 1 gives exactly zero.
    /// </summary>
    public double ReactiveVar => InputWatt * Math.Sqrt(1 - PowerFactor * PowerFactor) / PowerFactor;

    public double RatedAmpere => AcPower.Current(System, ApparentVoltAmpere, VoltageVolt);

    public static double TorqueNewtonMeter(double outputWatt, double speedPerMinute)
    {
        Guard.Positive(outputWatt);
        Guard.Positive(speedPerMinute);

        return outputWatt / (2 * Math.PI * speedPerMinute / 60);
    }

    /// <summary>
    /// The synchronous speed 60·f / p of the highest pole pair number p whose speed is not below the rated speed.
    /// A rated speed equal to a synchronous speed returns that speed, for a synchronous motor or one at no load.
    /// Null if the rated speed is above 60·f, the synchronous speed of one pole pair.
    /// </summary>
    public static double? SynchronousSpeedPerMinute(double speedPerMinute, double frequencyHz)
    {
        Guard.Positive(speedPerMinute);
        Guard.Positive(frequencyHz);

        double highest = 60 * frequencyHz;
        double ratio = highest / speedPerMinute;
        double nearestPairs = Math.Round(ratio);

        // 1500 1/min at 50 Hz gives a ratio of 2 that rounding may put a hair below or above 2. So it is compared with
        // a relative tolerance and not floored, which would give one pole pair and 50 % slip.
        if (nearestPairs >= 1 && Math.Abs(ratio - nearestPairs) <= 1e-9 * ratio)
        {
            return highest / nearestPairs;
        }

        if (ratio < 1)
        {
            return null;
        }

        return highest / Math.Floor(ratio);
    }
}

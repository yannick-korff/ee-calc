namespace EeCalc.Core;

public enum DampingCase
{
    /// <summary>
    /// ζ &gt; 1: two real time constants, no overshoot (aperiodic).
    /// </summary>
    Overdamped,

    /// <summary>
    /// ζ = 1: the fastest response without overshoot (aperiodic limit).
    /// </summary>
    CriticallyDamped,

    /// <summary>
    /// ζ &lt; 1: a damped oscillation around the final value.
    /// </summary>
    Underdamped,
}

/// <summary>
/// A series RLC circuit switched to the DC voltage U at t = 0. The capacitor starts at u_C(0) and the current at zero.
/// </summary>
/// <remarks>
/// The circuit is linear, so it answers the step ΔU = U − u_C(0): u_C = u_C(0) + ΔU·s(t). With α = R/(2L),
/// ω₀ = 1/√(L·C) and the damping ratio ζ = α/ω₀ = (R/2)·√(C/L), the unit step response s(t) is:
/// <list type="bullet">
/// <item>ζ &lt; 1: s = 1 − exp(−α·t)·(cos ω_d t + α/ω_d · sin ω_d t), with ω_d = ω₀·√(1 − ζ²),</item>
/// <item>ζ = 1: s = 1 − (1 + α·t)·exp(−α·t),</item>
/// <item>ζ &gt; 1: s = 1 + (s₂·exp(s₁·t) − s₁·exp(s₂·t)) / (s₁ − s₂), with s₁,₂ = −α ± √(α² − ω₀²).</item>
/// </list>
/// The current is i = C·du_C/dt. The critical resistance is R = 2·√(L/C).
/// </remarks>
public sealed class RlcStepResponse
{
    /// <summary>
    /// ζ within this distance of 1 counts as critically damped. The overdamped formula would divide two nearly equal
    /// roots there and lose its precision.
    /// </summary>
    private const double CriticalTolerance = 1e-6;

    public RlcStepResponse(double resistanceOhm, double inductanceHenry, double capacitanceFarad, double sourceVolt, double startVolt = 0)
    {
        Guard.NotNegative(resistanceOhm);
        Guard.Positive(inductanceHenry);
        Guard.Positive(capacitanceFarad);
        Guard.Finite(sourceVolt);
        Guard.Finite(startVolt);

        ResistanceOhm = resistanceOhm;
        InductanceHenry = inductanceHenry;
        CapacitanceFarad = capacitanceFarad;
        SourceVolt = sourceVolt;
        StartVolt = startVolt;

        Guard.Positive(NaturalAngularFrequency);
        Guard.Finite(DampingRatio);
        Guard.Finite(StepVolt);
    }

    public double ResistanceOhm { get; }

    public double InductanceHenry { get; }

    public double CapacitanceFarad { get; }

    /// <summary>
    /// U after the switch, the final value of u_C.
    /// </summary>
    public double SourceVolt { get; }

    /// <summary>
    /// u_C(0), which is continuous, so the capacitor keeps it at the switching moment.
    /// </summary>
    public double StartVolt { get; }

    /// <summary>
    /// ΔU = U − u_C(0), the step the circuit answers. Overshoot, rise and settling time refer to it.
    /// </summary>
    public double StepVolt => SourceVolt - StartVolt;

    /// <summary>
    /// α = R / (2L) in 1/s.
    /// </summary>
    public double DampingCoefficient => ResistanceOhm / (2 * InductanceHenry);

    /// <summary>
    /// ω₀ = 1/√(L·C) in rad/s.
    /// </summary>
    public double NaturalAngularFrequency => 1 / Math.Sqrt(InductanceHenry * CapacitanceFarad);

    public double DampingRatio => DampingCoefficient / NaturalAngularFrequency;

    public double CriticalResistanceOhm => 2 * Math.Sqrt(InductanceHenry / CapacitanceFarad);

    public DampingCase Case => Math.Abs(DampingRatio - 1) <= CriticalTolerance
        ? DampingCase.CriticallyDamped
        : DampingRatio > 1 ? DampingCase.Overdamped : DampingCase.Underdamped;

    /// <summary>
    /// ω_d = ω₀·√(1 − ζ²), only for the underdamped case.
    /// </summary>
    public double DampedAngularFrequency => NaturalAngularFrequency * Math.Sqrt(Math.Max(0, 1 - DampingRatio * DampingRatio));

    public double CapacitorVoltAt(double timeSecond)
    {
        Guard.NotNegative(timeSecond);
        return StartVolt + StepVolt * UnitStepAt(timeSecond);
    }

    public double CurrentAt(double timeSecond)
    {
        Guard.NotNegative(timeSecond);
        double alpha = DampingCoefficient;

        switch (Case)
        {
            case DampingCase.Underdamped:
                double omegaD = DampedAngularFrequency;
                return StepVolt / (omegaD * InductanceHenry) * Math.Exp(-alpha * timeSecond) * Math.Sin(omegaD * timeSecond);

            case DampingCase.CriticallyDamped:
                return StepVolt / InductanceHenry * timeSecond * Math.Exp(-alpha * timeSecond);

            default:
                (double s1, double s2) = RealRoots();
                return StepVolt / InductanceHenry * (Math.Exp(s1 * timeSecond) - Math.Exp(s2 * timeSecond)) / (s1 - s2);
        }
    }

    /// <summary>
    /// The overshoot of u_C beyond U in percent of the step ΔU: 100 %·exp(−π·ζ/√(1 − ζ²)), and zero without oscillation.
    /// </summary>
    public double OvershootPercent => Case == DampingCase.Underdamped
        ? 100 * Math.Exp(-Math.PI * DampingRatio / Math.Sqrt(1 - DampingRatio * DampingRatio))
        : 0;

    /// <summary>
    /// The time of the first peak of u_C, π/ω_d. Null without oscillation.
    /// </summary>
    public double? PeakTimeSecond => Case == DampingCase.Underdamped ? Math.PI / DampedAngularFrequency : null;

    /// <summary>
    /// The time of the highest current, where di/dt = 0.
    /// </summary>
    public double PeakCurrentTimeSecond
    {
        get
        {
            double alpha = DampingCoefficient;

            switch (Case)
            {
                case DampingCase.Underdamped:
                    double omegaD = DampedAngularFrequency;
                    return Math.Atan2(omegaD, alpha) / omegaD;

                case DampingCase.CriticallyDamped:
                    return 1 / alpha;

                default:
                    (double s1, double s2) = RealRoots();
                    return Math.Log(s2 / s1) / (s1 - s2);
            }
        }
    }

    public double PeakCurrentAmpere => CurrentAt(PeakCurrentTimeSecond);

    /// <summary>
    /// The time from 10 % to 90 % of the step, found by bisection on the rising edge, which is monotonic up to the first peak.
    /// </summary>
    public double RiseTimeSecond => TimeToFraction(0.9) - TimeToFraction(0.1);

    /// <summary>
    /// The exact time after which u_C stays within ±2 % of the step around its final value. Without damping (R = 0),
    /// it is infinite. Without a step it is zero.
    /// </summary>
    /// <remarks>
    /// The extrema of an oscillation lie at t_k = k·π/ω_d, and the k-th one misses the final value by M_pᵏ of the step,
    /// with M_p = exp(−π·ζ/√(1 − ζ²)). So the last extremum outside the band is the last k with M_pᵏ &gt; 2 %, and u_C
    /// enters the band for good between t_k and t_(k+1). The envelope estimate −ln(0.02·√(1 − ζ²))/α would overstate
    /// this time, by 16 % for ζ = 0.6.
    /// </remarks>
    public double SettlingTimeSecond
    {
        get
        {
            if (StepVolt == 0)
            {
                return 0;
            }

            if (Case != DampingCase.Underdamped)
            {
                return TimeToFraction(0.98);
            }

            if (DampingCoefficient == 0)
            {
                return double.PositiveInfinity;
            }

            double logOvershoot = -Math.PI * DampingRatio / Math.Sqrt(1 - DampingRatio * DampingRatio);
            double lastOutside = Math.Ceiling(Math.Log(0.02) / logOvershoot) - 1;
            double halfPeriod = Math.PI / DampedAngularFrequency;
            double lower = lastOutside * halfPeriod;
            double upper = lower + halfPeriod;

            if (!double.IsFinite(upper))
            {
                return double.PositiveInfinity;
            }

            // Between two extrema u_C is monotonic. After the start or an undershoot (k even) it rises through 98 %.
            // After an overshoot (k odd) it falls through 102 %.
            bool rising = lastOutside % 2 == 0;
            double bound = rising ? 0.98 : 1.02;

            for (int step = 0; step < 100; step++)
            {
                double middle = (lower + upper) / 2;

                if (Normalized(middle) < bound == rising)
                {
                    lower = middle;
                }
                else
                {
                    upper = middle;
                }
            }

            return (lower + upper) / 2;
        }
    }

    /// <summary>
    /// The first time at which u_C has covered the fraction of the step.
    /// </summary>
    private double TimeToFraction(double fraction)
    {
        double upper = PeakTimeSecond ?? 1 / NaturalAngularFrequency;

        // Without oscillation, the end of the search is moved out until the value is passed.
        while (Normalized(upper) < fraction)
        {
            upper *= 2;
        }

        double lower = 0;

        for (int step = 0; step < 100; step++)
        {
            double middle = (lower + upper) / 2;

            if (Normalized(middle) < fraction)
            {
                lower = middle;
            }
            else
            {
                upper = middle;
            }
        }

        return (lower + upper) / 2;
    }

    /// <summary>
    /// (u_C − u_C(0)) / ΔU, which rises from 0 to 1 whatever the sign of the step is. Without a step it is 1 at once.
    /// </summary>
    private double Normalized(double timeSecond)
    {
        return StepVolt == 0 ? 1 : UnitStepAt(timeSecond);
    }

    /// <summary>
    /// The response s(t) to a step of 1 V from an empty capacitor.
    /// </summary>
    private double UnitStepAt(double timeSecond)
    {
        double alpha = DampingCoefficient;

        switch (Case)
        {
            case DampingCase.Underdamped:
                double omegaD = DampedAngularFrequency;
                return 1 - Math.Exp(-alpha * timeSecond)
                    * (Math.Cos(omegaD * timeSecond) + alpha / omegaD * Math.Sin(omegaD * timeSecond));

            case DampingCase.CriticallyDamped:
                return 1 - (1 + alpha * timeSecond) * Math.Exp(-alpha * timeSecond);

            default:
                (double s1, double s2) = RealRoots();
                return 1 + (s2 * Math.Exp(s1 * timeSecond) - s1 * Math.Exp(s2 * timeSecond)) / (s1 - s2);
        }
    }

    private (double First, double Second) RealRoots()
    {
        double alpha = DampingCoefficient;
        double omega0 = NaturalAngularFrequency;

        // Written as ω₀² / (−α − root) for s₁, because −α + root would cancel to nearly zero for strong damping.
        double root = Math.Sqrt(alpha * alpha - omega0 * omega0);
        double second = -alpha - root;
        double first = omega0 * omega0 / second;

        return (first, second);
    }
}

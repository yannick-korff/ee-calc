namespace EeCalc.Core;

public enum FirstOrderCircuit
{
    /// <summary>
    /// R in series with C. The state is the capacitor voltage u_C.
    /// </summary>
    Rc,

    /// <summary>
    /// R in series with L. The state is the inductor current i_L.
    /// </summary>
    Rl,
}

/// <summary>
/// Switching an RC or RL series circuit to a DC voltage U at t = 0. Discharging is the same with U = 0.
/// </summary>
/// <remarks>
/// The state, u_C or i_L, moves from its start value to its final value with the time constant τ:
/// x(t) = x_∞ + (x₀ − x_∞)·exp(−t/τ), with τ = R·C and u_C,∞ = U, or τ = L/R and i_L,∞ = U/R.
/// After τ it has covered 63.2 % of the step, and after 5τ it has covered 99.3 %. The other quantity follows
/// from the state: i(t) = (U − u_C)/R in the RC circuit and u_L(t) = U − R·i_L in the RL circuit.
/// </remarks>
public sealed class FirstOrderTransient
{
    public FirstOrderTransient(FirstOrderCircuit circuit, double resistanceOhm, double reactivePart, double sourceVolt, double startValue)
    {
        Guard.Positive(resistanceOhm);
        Guard.Positive(reactivePart);
        Guard.Finite(sourceVolt);
        Guard.Finite(startValue);

        Circuit = circuit;
        ResistanceOhm = resistanceOhm;
        ReactivePart = reactivePart;
        SourceVolt = sourceVolt;
        StartValue = startValue;

        Guard.Positive(TimeConstantSecond);
        Guard.Finite(FinalValue);
    }

    public FirstOrderCircuit Circuit { get; }

    public double ResistanceOhm { get; }

    /// <summary>
    /// C in farad for the RC circuit or L in henry for the RL circuit.
    /// </summary>
    public double ReactivePart { get; }

    public double SourceVolt { get; }

    /// <summary>
    /// u_C(0) in volt or i_L(0) in ampere. Both are continuous, so they keep their value at the switching moment.
    /// </summary>
    public double StartValue { get; }

    public double TimeConstantSecond => Circuit == FirstOrderCircuit.Rc ? ResistanceOhm * ReactivePart : ReactivePart / ResistanceOhm;

    /// <summary>
    /// u_C,∞ = U or i_L,∞ = U/R.
    /// </summary>
    public double FinalValue => Circuit == FirstOrderCircuit.Rc ? SourceVolt : SourceVolt / ResistanceOhm;

    public double StateAt(double timeSecond)
    {
        Guard.NotNegative(timeSecond);
        return FinalValue + (StartValue - FinalValue) * Math.Exp(-timeSecond / TimeConstantSecond);
    }

    /// <summary>
    /// The current i(t) in the RC circuit or the inductor voltage u_L(t) in the RL circuit.
    /// </summary>
    public double CounterpartAt(double timeSecond)
    {
        double state = StateAt(timeSecond);

        return Circuit == FirstOrderCircuit.Rc
            ? (SourceVolt - state) / ResistanceOhm
            : SourceVolt - ResistanceOhm * state;
    }

    /// <summary>
    /// The time until the state reaches the target: t = τ·ln((x₀ − x_∞) / (x − x_∞)).
    /// Null if the target does not lie between the start and the final value, so it is never reached.
    /// </summary>
    public double? TimeToReach(double target)
    {
        Guard.Finite(target);

        if (target == StartValue)
        {
            return 0;
        }

        double ratio = (StartValue - FinalValue) / (target - FinalValue);

        if (!(ratio > 1) || !double.IsFinite(ratio))
        {
            return null;
        }

        return TimeConstantSecond * Math.Log(ratio);
    }

    /// <summary>
    /// The energy turned into heat in R during the whole transient. For the RC circuit, ½·C·(U − u_C(0))²: charging a
    /// capacitor from zero through a resistor always loses as much energy as the capacitor stores, whatever R is.
    /// When an RL circuit discharges with U = 0, R takes the whole stored energy ½·L·i_L(0)². With U ≠ 0 the source keeps
    /// feeding R after the transient, so the heat grows without limit and is not given.
    /// </summary>
    public double? HeatJoule => Circuit switch
    {
        FirstOrderCircuit.Rc => 0.5 * ReactivePart * Math.Pow(SourceVolt - StartValue, 2),
        _ when SourceVolt == 0 => 0.5 * ReactivePart * StartValue * StartValue,
        _ => null,
    };

    /// <summary>
    /// ½·C·u_C² or ½·L·i_L² at the end of the transient.
    /// </summary>
    public double FinalEnergyJoule => 0.5 * ReactivePart * FinalValue * FinalValue;
}

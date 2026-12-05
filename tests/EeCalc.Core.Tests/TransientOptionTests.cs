using EeCalc.Core;

namespace EeCalc.Core.Tests;

/// <summary>
/// Every select option of the transient cards at the core level: both first-order circuits RC and RL with charging,
/// discharging and a negative source, and all three damping cases of the RLC step response with the switch points
/// between them. Edge cases cover zero, very small and very large values and the exceptions for invalid input.
/// </summary>
public class TransientOptionTests
{
    // Worked by hand: RC with 1 kΩ and 1 µF gives τ = R·C = 1 ms and u_C,∞ = U = 10 V.
    // RL with 10 Ω and 100 mH gives τ = L/R = 10 ms and i_L,∞ = U/R = 12 V / 10 Ω = 1.2 A.
    [Theory]
    [InlineData(FirstOrderCircuit.Rc, 1e3, 1e-6, 10, 1e-3, 10)]
    [InlineData(FirstOrderCircuit.Rl, 10, 0.1, 12, 10e-3, 1.2)]
    public void EachCircuitHasItsTimeConstantAndFinalValue(FirstOrderCircuit circuit, double resistance, double reactivePart, double source, double tau, double finalValue)
    {
        var transient = new FirstOrderTransient(circuit, resistance, reactivePart, source, 0);

        Assert.Equal(tau, transient.TimeConstantSecond, tau * 1e-12);
        Assert.Equal(finalValue, transient.FinalValue, finalValue * 1e-12);
        Assert.Equal(0, transient.StateAt(0));
        Assert.Equal(finalValue * (1 - Math.Exp(-1)), transient.StateAt(tau), finalValue * 1e-12);
    }

    [Fact]
    public void TheRcCounterpartIsTheCurrentThroughR()
    {
        // Worked by hand: u_C(0) = 4 V, U = 10 V, R = 1 kΩ. i(0⁺) = (10 V − 4 V) / 1 kΩ = 6 mA.
        // After τ: u_C = 10 − 6·e⁻¹ = 7.7927 V, i = 6 mA · e⁻¹ = 2.2073 mA.
        var charge = new FirstOrderTransient(FirstOrderCircuit.Rc, 1e3, 1e-6, 10, 4);

        Assert.Equal(6e-3, charge.CounterpartAt(0), 1e-15);
        Assert.Equal(7.79272, charge.StateAt(1e-3), 1e-5);
        Assert.Equal(2.20728e-3, charge.CounterpartAt(1e-3), 1e-8);
    }

    [Fact]
    public void TheRlCounterpartIsTheCoilVoltage()
    {
        // Worked by hand: i_L(0) = 0.2 A, U = 12 V, R = 10 Ω. u_L(0⁺) = 12 V − 10 Ω · 0.2 A = 10 V.
        // u_L = L·di/dt decays with the same τ = 10 ms, so after τ it is 10 V · e⁻¹ = 3.6788 V.
        var rise = new FirstOrderTransient(FirstOrderCircuit.Rl, 10, 0.1, 12, 0.2);

        Assert.Equal(10, rise.CounterpartAt(0), 1e-12);
        Assert.Equal(3.67879, rise.CounterpartAt(10e-3), 1e-5);
    }

    [Fact]
    public void TheRcHeatHoldsForAnyStartVoltage()
    {
        // Worked by hand: from 4 V to 10 V with 1 µF. The source delivers C·U·ΔU = 1 µF · 10 V · 6 V = 60 µJ.
        // The capacitor gains ½·C·(10² − 4²) V² = 42 µJ. So R takes 18 µJ = ½·C·(U − u_C(0))².
        var charge = new FirstOrderTransient(FirstOrderCircuit.Rc, 1e3, 1e-6, 10, 4);

        Assert.Equal(18e-6, charge.HeatJoule!.Value, 1e-15);
        Assert.Equal(50e-6, charge.FinalEnergyJoule, 1e-15);
    }

    [Fact]
    public void TheRlCircuitOnASourceGivesNoHeat()
    {
        // With U ≠ 0 the source feeds R for ever, so the heat has no end. W_L(∞) = ½ · 0.1 H · (1.2 A)² = 72 mJ.
        var rise = new FirstOrderTransient(FirstOrderCircuit.Rl, 10, 0.1, 12, 0);

        Assert.Null(rise.HeatJoule);
        Assert.Equal(72e-3, rise.FinalEnergyJoule, 1e-15);
    }

    [Fact]
    public void ACapacitorDischargesWithZeroSourceVoltage()
    {
        // Worked by hand: 10 V on 1 µF through 1 kΩ. u_C(τ) = 10 V · e⁻¹ = 3.6788 V, i(0⁺) = −10 V / 1 kΩ = −10 mA.
        // The whole stored energy ½ · 1 µF · (10 V)² = 50 µJ turns into heat.
        var discharge = new FirstOrderTransient(FirstOrderCircuit.Rc, 1e3, 1e-6, 0, 10);

        Assert.Equal(0, discharge.FinalValue);
        Assert.Equal(3.67879, discharge.StateAt(1e-3), 1e-5);
        Assert.Equal(-10e-3, discharge.CounterpartAt(0), 1e-15);
        Assert.Equal(50e-6, discharge.HeatJoule!.Value, 1e-15);
        Assert.Equal(0, discharge.FinalEnergyJoule);
    }

    [Fact]
    public void ACoilDischargesWithZeroSourceVoltage()
    {
        // Worked by hand: 1.2 A in 100 mH through 10 Ω. The current keeps its direction, so u_L(0⁺) = −R·i = −12 V.
        // R takes the whole stored energy ½·L·i_L(0)² = ½ · 0.1 H · (1.2 A)² = 72 mJ.
        var discharge = new FirstOrderTransient(FirstOrderCircuit.Rl, 10, 0.1, 0, 1.2);

        Assert.Equal(0, discharge.FinalValue);
        Assert.Equal(-12, discharge.CounterpartAt(0), 1e-12);
        Assert.Equal(1.2 * Math.Exp(-1), discharge.StateAt(10e-3), 1e-12);
        Assert.Equal(72e-3, discharge.HeatJoule!.Value, 1e-15);
        Assert.Equal(0, discharge.FinalEnergyJoule);
    }

    [Fact]
    public void ANegativeSourceVoltageMirrorsTheResponse()
    {
        var positive = new FirstOrderTransient(FirstOrderCircuit.Rl, 10, 0.1, 12, 0);
        var negative = new FirstOrderTransient(FirstOrderCircuit.Rl, 10, 0.1, -12, 0);

        Assert.Equal(-1.2, negative.FinalValue, 1e-12);
        Assert.Equal(-positive.StateAt(5e-3), negative.StateAt(5e-3), 1e-12);
        Assert.Equal(positive.TimeToReach(0.6)!.Value, negative.TimeToReach(-0.6)!.Value, 1e-15);
    }

    [Fact]
    public void AFallingStateReachesATargetBelowItsStart()
    {
        // Worked by hand: from 10 V to 0 V, the half value 5 V is reached after τ·ln 2 = 0.69315 ms.
        var discharge = new FirstOrderTransient(FirstOrderCircuit.Rc, 1e3, 1e-6, 0, 10);

        Assert.Equal(1e-3 * Math.Log(2), discharge.TimeToReach(5)!.Value, 1e-15);
        Assert.Null(discharge.TimeToReach(11));
        Assert.Null(discharge.TimeToReach(-1));
    }

    [Fact]
    public void TheFinalValueIsNeverReached()
    {
        var charge = new FirstOrderTransient(FirstOrderCircuit.Rc, 1e3, 1e-6, 10, 0);

        Assert.Null(charge.TimeToReach(10));
        Assert.Equal(0, charge.TimeToReach(0)!.Value);
    }

    [Fact]
    public void AStateThatStartsAtItsFinalValueStaysThere()
    {
        // u_C(0) = U, so there is no step: i = 0 and no heat.
        var settled = new FirstOrderTransient(FirstOrderCircuit.Rc, 1e3, 1e-6, 10, 10);

        Assert.Equal(10, settled.StateAt(1e-3));
        Assert.Equal(0, settled.CounterpartAt(0));
        Assert.Equal(0, settled.HeatJoule!.Value);
        Assert.Equal(0, settled.TimeToReach(10)!.Value);
        Assert.Null(settled.TimeToReach(5));
    }

    [Fact]
    public void AfterAVeryLongTimeTheStateIsFinal()
    {
        // exp(−10⁶) underflows to zero, so the state is exactly final and the counterpart is zero.
        var rise = new FirstOrderTransient(FirstOrderCircuit.Rl, 10, 0.1, 12, 0);

        Assert.Equal(1.2, rise.StateAt(1e4), 1e-15);
        Assert.Equal(0, rise.CounterpartAt(1e4), 1e-12);
    }

    // Worked by hand: 1 mΩ · 1 pF = 1 fs, and 1 GΩ · 1 F = 10⁹ s. For RL: 1 nH / 1 kΩ = 1 ps, and 1 kH / 1 µΩ = 10⁹ s.
    [Theory]
    [InlineData(FirstOrderCircuit.Rc, 1e-3, 1e-12, 1e-15)]
    [InlineData(FirstOrderCircuit.Rc, 1e9, 1, 1e9)]
    [InlineData(FirstOrderCircuit.Rl, 1e3, 1e-9, 1e-12)]
    [InlineData(FirstOrderCircuit.Rl, 1e-6, 1e3, 1e9)]
    public void VerySmallAndVeryLargeTimeConstantsStayExact(FirstOrderCircuit circuit, double resistance, double reactivePart, double tau)
    {
        var transient = new FirstOrderTransient(circuit, resistance, reactivePart, 1, 0);

        Assert.Equal(tau, transient.TimeConstantSecond, tau * 1e-12);
        Assert.Equal(Math.Log(2) * tau, transient.TimeToReach(transient.FinalValue / 2)!.Value, tau * 1e-12);
    }

    [Theory]
    [InlineData(FirstOrderCircuit.Rc, 0, 1e-6, 10, 0)]
    [InlineData(FirstOrderCircuit.Rc, -1, 1e-6, 10, 0)]
    [InlineData(FirstOrderCircuit.Rc, double.NaN, 1e-6, 10, 0)]
    [InlineData(FirstOrderCircuit.Rc, 1e3, 0, 10, 0)]
    [InlineData(FirstOrderCircuit.Rl, 10, double.PositiveInfinity, 10, 0)]
    [InlineData(FirstOrderCircuit.Rl, 10, 0.1, double.NaN, 0)]
    [InlineData(FirstOrderCircuit.Rc, 1e3, 1e-6, 10, double.NegativeInfinity)]
    public void InvalidFirstOrderInputsAreRejected(FirstOrderCircuit circuit, double resistance, double reactivePart, double source, double start)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new FirstOrderTransient(circuit, resistance, reactivePart, source, start));
    }

    [Fact]
    public void ATimeConstantThatUnderflowsIsRejected()
    {
        // 10⁻²⁰⁰ Ω · 10⁻²⁰⁰ F = 10⁻⁴⁰⁰ s, which is zero in double precision.
        Assert.Throws<ArgumentOutOfRangeException>(() => new FirstOrderTransient(FirstOrderCircuit.Rc, 1e-200, 1e-200, 1, 0));
    }

    [Fact]
    public void AFinalCurrentThatOverflowsIsRejected()
    {
        // U/R = 10³⁰⁰ V / 10⁻³⁰⁰ Ω is infinite in double precision.
        Assert.Throws<ArgumentOutOfRangeException>(() => new FirstOrderTransient(FirstOrderCircuit.Rl, 1e-300, 1, 1e300, 0));
    }

    [Fact]
    public void ANegativeTimeOrAnInvalidTargetIsRejected()
    {
        var charge = new FirstOrderTransient(FirstOrderCircuit.Rc, 1e3, 1e-6, 10, 0);

        Assert.Throws<ArgumentOutOfRangeException>(() => charge.StateAt(-1e-9));
        Assert.Throws<ArgumentOutOfRangeException>(() => charge.CounterpartAt(-1e-9));
        Assert.Throws<ArgumentOutOfRangeException>(() => charge.TimeToReach(double.NaN));
    }

    // L = 1 H and C = 1 F give ω₀ = 1 rad/s and ζ = R/2. So R = 1, 2 and 4 Ω give ζ = 0.5, 1 and 2.
    [Theory]
    [InlineData(1, DampingCase.Underdamped)]
    [InlineData(2, DampingCase.CriticallyDamped)]
    [InlineData(4, DampingCase.Overdamped)]
    public void TheResistanceSelectsTheDampingCase(double resistance, DampingCase expected)
    {
        var response = new RlcStepResponse(resistance, 1, 1, 1);

        Assert.Equal(expected, response.Case);
        Assert.Equal(resistance / 2, response.DampingRatio, 1e-15);
        Assert.Equal(0, response.CapacitorVoltAt(0), 1e-15);
        Assert.Equal(0, response.CurrentAt(0), 1e-15);
        Assert.Equal(1, response.CapacitorVoltAt(200), 1e-12);
    }

    [Fact]
    public void TheUnderdampedCaseHasAPeakAndADampedFrequency()
    {
        // Worked by hand: ζ = 0.5, ω_d = √(1 − 0.25) = 0.86603 rad/s, t_p = π/ω_d = 3.6276 s,
        // overshoot = exp(−π · 0.5 / 0.86603) = 16.303 %.
        var response = new RlcStepResponse(1, 1, 1, 1);

        Assert.Equal(0.866025, response.DampedAngularFrequency, 1e-6);
        Assert.Equal(3.62760, response.PeakTimeSecond!.Value, 1e-5);
        Assert.Equal(16.3034, response.OvershootPercent, 1e-4);
        Assert.Equal(1.163034, response.CapacitorVoltAt(response.PeakTimeSecond.Value), 1e-6);
    }

    [Theory]
    [InlineData(2)]
    [InlineData(4)]
    public void WithoutOscillationThereIsNoPeakAndNoDampedFrequency(double resistance)
    {
        var response = new RlcStepResponse(resistance, 1, 1, 1);

        Assert.Null(response.PeakTimeSecond);
        Assert.Equal(0, response.OvershootPercent);
        Assert.Equal(0, response.DampedAngularFrequency);
    }

    // Within 10⁻⁶ of ζ = 1 the critically damped formula is used. Just outside it the other two take over.
    [Theory]
    [InlineData(1 - 0.5e-6, DampingCase.CriticallyDamped)]
    [InlineData(1 + 0.5e-6, DampingCase.CriticallyDamped)]
    [InlineData(1 - 2e-6, DampingCase.Underdamped)]
    [InlineData(1 + 2e-6, DampingCase.Overdamped)]
    public void TheCriticalBandIsOneMillionthWide(double dampingRatio, DampingCase expected)
    {
        var response = new RlcStepResponse(2 * dampingRatio, 1, 1, 1);

        Assert.Equal(expected, response.Case);

        // All three formulas give 1 − (1 + t)·e^(−t) at t = 2 s within the precision of ζ.
        Assert.Equal(1 - 3 * Math.Exp(-2), response.CapacitorVoltAt(2), 1e-5);
    }

    [Fact]
    public void WithoutResistanceTheCircuitOscillatesForever()
    {
        // Worked by hand: R = 0, L = 1 mH, C = 10 µF, U = 1 V. ω₀ = 10⁴ rad/s. u_C = U·(1 − cos ω₀t) peaks at 2U
        // after π/ω₀. i = U·√(C/L)·sin ω₀t peaks at 0.1 A after π/(2ω₀). The rise time is (acos 0.1 − acos 0.9)/ω₀.
        var response = new RlcStepResponse(0, 1e-3, 10e-6, 1);

        Assert.Equal(DampingCase.Underdamped, response.Case);
        Assert.Equal(0, response.DampingRatio);
        Assert.Equal(100, response.OvershootPercent, 1e-12);
        Assert.Equal(2, response.CapacitorVoltAt(Math.PI / 1e4), 1e-12);
        Assert.Equal(Math.PI / 2e4, response.PeakCurrentTimeSecond, 1e-15);
        Assert.Equal(0.1, response.PeakCurrentAmpere, 1e-12);
        Assert.Equal((Math.Acos(0.1) - Math.Acos(0.9)) / 1e4, response.RiseTimeSecond, 1e-12);
        Assert.Equal(double.PositiveInfinity, response.SettlingTimeSecond);
    }

    [Fact]
    public void AVeryWeakDampingStillSettles()
    {
        // Worked by hand: ζ = 10⁻⁶ with L = C = 1, so α = 10⁻⁶ 1/s. Overshoot M_p = exp(−π·10⁻⁶) = 99.99969 %.
        // The last extremum outside the band is k = ⌈ln 0.02 / ln M_p⌉ − 1 = ⌈1245235.6⌉ − 1 = 1245235 at
        // t_k = k·π/ω_d = 3912021.128 s. So u_C enters the band within the next half period of π s and stays there.
        var response = new RlcStepResponse(2e-6, 1, 1, 1);
        double settling = response.SettlingTimeSecond;

        Assert.Equal(99.99969, response.OvershootPercent, 1e-5);
        Assert.InRange(settling, 3912021.12, 3912021.13 + Math.PI);
        Assert.Equal(0.02, Math.Abs(response.CapacitorVoltAt(settling) - 1), 1e-6);
    }

    [Fact]
    public void AVeryStrongDampingActsLikeAnRcCircuit()
    {
        // R = 1 kΩ, L = 1 µH, C = 1 µF give ζ = 500. The coil only adds a delay of about L/R = 1 ns, so u_C follows
        // R·C charging with τ = 1 ms. Worked by hand: rise time τ·ln 9 = 2.19722 ms, settling time τ·ln 50 = 3.91202 ms.
        var response = new RlcStepResponse(1e3, 1e-6, 1e-6, 1);

        Assert.Equal(DampingCase.Overdamped, response.Case);
        Assert.Equal(2.19722e-3, response.RiseTimeSecond, 2.19722e-3 * 1e-5);
        Assert.Equal(3.91202e-3, response.SettlingTimeSecond, 3.91202e-3 * 1e-5);
    }

    // Worked by hand: with ζ = 0.5 the normalized rise time ω₀·t_r is 1.63757 at any scale. L = 1 nH and 1 pF give
    // ω₀ = 1/√(10⁻²¹) = 3.16228·10¹⁰ rad/s. L = 1 kH and 1 F give ω₀ = 1/√(10³) = 0.0316228 rad/s.
    [Theory]
    [InlineData(1e-9, 1e-12)]
    [InlineData(1e3, 1)]
    public void TheResponseScalesWithTheNaturalFrequency(double inductance, double capacitance)
    {
        double resistance = Math.Sqrt(inductance / capacitance);
        var response = new RlcStepResponse(resistance, inductance, capacitance, 1);
        double omega0 = 1 / Math.Sqrt(inductance * capacitance);

        Assert.Equal(0.5, response.DampingRatio, 1e-12);
        Assert.Equal(1.63757, response.RiseTimeSecond * omega0, 1e-5);
    }

    [Fact]
    public void ANegativeStepMirrorsTheResponse()
    {
        var positive = new RlcStepResponse(1, 1, 1, 10);
        var negative = new RlcStepResponse(1, 1, 1, -10);

        Assert.Equal(-positive.CapacitorVoltAt(2), negative.CapacitorVoltAt(2), 1e-12);
        Assert.Equal(-positive.PeakCurrentAmpere, negative.PeakCurrentAmpere, 1e-12);
        Assert.Equal(positive.RiseTimeSecond, negative.RiseTimeSecond, 1e-12);
        Assert.Equal(positive.SettlingTimeSecond, negative.SettlingTimeSecond, 1e-12);
    }

    // Without a step nothing moves, so every case has zero rise and settling time.
    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(4)]
    public void AZeroStepGivesNoResponse(double resistance)
    {
        var response = new RlcStepResponse(resistance, 1, 1, 0);

        Assert.Equal(0, response.CapacitorVoltAt(1));
        Assert.Equal(0, response.CurrentAt(1));
        Assert.Equal(0, response.RiseTimeSecond, 1e-12);
        Assert.Equal(0, response.SettlingTimeSecond);
    }

    // The overshoot is exactly 2 % at ζ = 0.779703, and the 2 % settling time jumps there. Worked by hand with
    // ω₀ = 1 rad/s: ζ = 0.7796 has 2.0026 % overshoot. Its peak at t_p = π/√(1 − ζ²) = 5.0163 s leaves the band, and
    // u_C falls back through 102 % at 5.06838 s. ζ = 0.7798 has 1.9975 % overshoot, so the peak stays in the band and
    // the first crossing of 98 % at 3.60319 s is the settling time.
    [Theory]
    [InlineData(0.7796, 5.06838)]
    [InlineData(0.7798, 3.60319)]
    public void TheSettlingTimeJumpsAtTwoPercentOvershoot(double dampingRatio, double settlingTime)
    {
        var response = new RlcStepResponse(2 * dampingRatio, 1, 1, 1);

        Assert.Equal(settlingTime, response.SettlingTimeSecond, 1e-4);
    }

    [Fact]
    public void AChargedCapacitorDischargesThroughTheCoil()
    {
        // Worked by hand: u_C(0) = 10 V, U = 0, L = C = 1, R = 1 Ω, so ζ = 0.5 and the step is ΔU = −10 V.
        // u_C = 10 V − 10 V·s(t). At t_p = 3.6276 s, s = 1.163034, so u_C = 10 − 11.63034 = −1.63034 V.
        // The current is −10 times the current of a 1 V step, i = −10 V/(ω_d·L)·e^(−αt)·sin ω_d t.
        var discharge = new RlcStepResponse(1, 1, 1, 0, 10);
        var unit = new RlcStepResponse(1, 1, 1, 1);

        Assert.Equal(-10, discharge.StepVolt);
        Assert.Equal(10, discharge.CapacitorVoltAt(0));
        Assert.Equal(0, discharge.CurrentAt(0), 1e-15);
        Assert.Equal(-1.63034, discharge.CapacitorVoltAt(discharge.PeakTimeSecond!.Value), 1e-5);
        Assert.Equal(-10 * unit.PeakCurrentAmpere, discharge.PeakCurrentAmpere, 1e-12);
        Assert.Equal(16.3034, discharge.OvershootPercent, 1e-4);
        Assert.Equal(unit.RiseTimeSecond, discharge.RiseTimeSecond, 1e-12);
        Assert.Equal(unit.SettlingTimeSecond, discharge.SettlingTimeSecond, 1e-12);
    }

    [Fact]
    public void AStartVoltageShiftsTheResponseByTheStep()
    {
        // Worked by hand: u_C(0) = 4 V and U = 10 V, so ΔU = 6 V. With L = C = 1 and R = 4 Ω (ζ = 2) the response
        // is u_C = 4 V + 6 V·s(t). The times refer to the step, so they equal those of the 1 V step from 0 V.
        var shifted = new RlcStepResponse(4, 1, 1, 10, 4);
        var unit = new RlcStepResponse(4, 1, 1, 1);

        Assert.Equal(6, shifted.StepVolt);
        Assert.Equal(4 + 6 * unit.CapacitorVoltAt(2), shifted.CapacitorVoltAt(2), 1e-12);
        Assert.Equal(6 * unit.CurrentAt(2), shifted.CurrentAt(2), 1e-12);
        Assert.Equal(unit.RiseTimeSecond, shifted.RiseTimeSecond, 1e-12);
        Assert.Equal(unit.SettlingTimeSecond, shifted.SettlingTimeSecond, 1e-12);
    }

    [Fact]
    public void AStartVoltageEqualToUGivesNoStep()
    {
        // u_C(0) = U = 5 V, so ΔU = 0 and nothing moves.
        var settled = new RlcStepResponse(1, 1, 1, 5, 5);

        Assert.Equal(0, settled.StepVolt);
        Assert.Equal(5, settled.CapacitorVoltAt(3));
        Assert.Equal(0, settled.CurrentAt(3));
        Assert.Equal(0, settled.SettlingTimeSecond);
    }

    [Fact]
    public void AStepThatOverflowsIsRejected()
    {
        // ΔU = 10³⁰⁸ V − (−10³⁰⁸ V) is infinite in double precision.
        Assert.Throws<ArgumentOutOfRangeException>(() => new RlcStepResponse(1, 1, 1, 1e308, -1e308));
        Assert.Throws<ArgumentOutOfRangeException>(() => new RlcStepResponse(1, 1, 1, 1, double.NaN));
    }

    [Theory]
    [InlineData(-1, 1, 1, 1)]
    [InlineData(double.NaN, 1, 1, 1)]
    [InlineData(1, 0, 1, 1)]
    [InlineData(1, 1, -1, 1)]
    [InlineData(1, double.NaN, 1, 1)]
    [InlineData(1, 1, 1, double.PositiveInfinity)]
    public void InvalidRlcInputsAreRejected(double resistance, double inductance, double capacitance, double step)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new RlcStepResponse(resistance, inductance, capacitance, step));
    }

    [Fact]
    public void ANaturalFrequencyThatOverflowsIsRejected()
    {
        // L·C = 10⁻²⁰⁰ H · 10⁻²⁰⁰ F underflows to zero, so ω₀ = 1/√(L·C) is infinite.
        Assert.Throws<ArgumentOutOfRangeException>(() => new RlcStepResponse(1, 1e-200, 1e-200, 1));
    }

    [Fact]
    public void ADampingRatioThatOverflowsIsRejected()
    {
        // α = R/(2L) = 10³⁰⁰ Ω / (2 · 10⁻³⁰⁰ H) is infinite, while ω₀ = 1/√(10⁻³⁰⁰ · 10³⁰⁰) = 1 rad/s is fine.
        Assert.Throws<ArgumentOutOfRangeException>(() => new RlcStepResponse(1e300, 1e-300, 1e300, 1));
    }

    [Fact]
    public void ANegativeTimeIsRejectedByTheRlcResponse()
    {
        var response = new RlcStepResponse(1, 1, 1, 1);

        Assert.Throws<ArgumentOutOfRangeException>(() => response.CapacitorVoltAt(-1));
        Assert.Throws<ArgumentOutOfRangeException>(() => response.CurrentAt(-1));
    }
}

using EeCalc.Core;

namespace EeCalc.Core.Tests;

public class TransientTests
{
    [Fact]
    public void AfterOneTimeConstantTheCapacitorIsAt63Percent()
    {
        // 1 kΩ and 1 µF: τ = 1 ms. Worked by hand: 1 − e⁻¹ = 63.212 % after τ, 1 − e⁻⁵ = 99.326 % after 5τ.
        var charge = new FirstOrderTransient(FirstOrderCircuit.Rc, 1e3, 1e-6, 10, 0);

        Assert.Equal(1e-3, charge.TimeConstantSecond, 1e-15);
        Assert.Equal(6.3212, charge.StateAt(1e-3), 1e-4);
        Assert.Equal(9.9326, charge.StateAt(5e-3), 1e-4);
        Assert.Equal(10e-3, charge.CounterpartAt(0), 1e-15);
    }

    [Fact]
    public void HalfTheStepTakesTauTimesLnTwo()
    {
        // Worked by hand: 10 V · (1 − exp(−t/τ)) = 5 V gives t = τ·ln 2 = 0.6931 ms.
        var charge = new FirstOrderTransient(FirstOrderCircuit.Rc, 1e3, 1e-6, 10, 0);

        Assert.Equal(1e-3 * Math.Log(2), charge.TimeToReach(5)!.Value, 1e-15);
        Assert.Null(charge.TimeToReach(10));
        Assert.Null(charge.TimeToReach(-1));
    }

    [Fact]
    public void ChargingThroughAResistorLosesAsMuchAsIsStored()
    {
        // Worked by hand: W = ½·C·U² = ½ · 100 µF · (12 V)² = 7.2 mJ, stored and turned into heat alike.
        var charge = new FirstOrderTransient(FirstOrderCircuit.Rc, 47, 100e-6, 12, 0);

        Assert.Equal(charge.FinalEnergyJoule, charge.HeatJoule!.Value, 1e-15);
        Assert.Equal(7.2e-3, charge.FinalEnergyJoule, 1e-15);
    }

    [Fact]
    public void TheInductorCurrentRisesToUOverR()
    {
        // 10 Ω and 100 mH on 12 V: τ = 10 ms, i_∞ = 1.2 A, u_L(0) = 12 V.
        var rise = new FirstOrderTransient(FirstOrderCircuit.Rl, 10, 0.1, 12, 0);

        Assert.Equal(10e-3, rise.TimeConstantSecond, 1e-15);
        Assert.Equal(1.2, rise.FinalValue, 1e-12);
        Assert.Equal(12, rise.CounterpartAt(0), 1e-12);
    }

    [Fact]
    public void TheUnderdampedResponseMatchesOgata()
    {
        // Ogata, Modern Control Engineering, example 5-1: ζ = 0.6, ω_n = 5 rad/s gives
        // t_p = 0.785 s and M_p = 9.48 %. Here: L = 1 H, C = 0.04 F, R = 2ζω_n·L = 6 Ω.
        var response = new RlcStepResponse(6, 1, 0.04, 1);

        Assert.Equal(DampingCase.Underdamped, response.Case);
        Assert.Equal(0.6, response.DampingRatio, 1e-12);
        Assert.Equal(0.785, response.PeakTimeSecond!.Value, 1e-3);
        Assert.Equal(9.48, response.OvershootPercent, 0.01);
        Assert.Equal(1.0948, response.CapacitorVoltAt(response.PeakTimeSecond.Value), 1e-4);
    }

    [Fact]
    public void TheCriticalResistanceGivesTheCriticalCase()
    {
        // Worked by hand: R = 2·√(L/C) = 2·√(1 mH / 10 µF) = 2·√(100 Ω²) = 20 Ω.
        var response = new RlcStepResponse(20, 1e-3, 10e-6, 1);

        Assert.Equal(20, response.CriticalResistanceOhm, 1e-9);
        Assert.Equal(DampingCase.CriticallyDamped, response.Case);
        Assert.Equal(0, response.OvershootPercent);
    }

    [Fact]
    public void AllCasesAgreeNearTheCriticalResistance()
    {
        // The three formulas must join without a jump.
        var under = new RlcStepResponse(20 * (1 - 1e-4), 1e-3, 10e-6, 1);
        var critical = new RlcStepResponse(20, 1e-3, 10e-6, 1);
        var over = new RlcStepResponse(20 * (1 + 1e-4), 1e-3, 10e-6, 1);

        foreach (double time in new[] { 50e-6, 100e-6, 300e-6 })
        {
            Assert.Equal(critical.CapacitorVoltAt(time), under.CapacitorVoltAt(time), 1e-4);
            Assert.Equal(critical.CapacitorVoltAt(time), over.CapacitorVoltAt(time), 1e-4);
            Assert.Equal(critical.CurrentAt(time), over.CurrentAt(time), 1e-4);
        }
    }

    [Fact]
    public void TheOverdampedCurrentIsTheDerivativeOfTheVoltage()
    {
        // ζ = (100 Ω / 2)·√(10 µF / 1 mH) = 5, so the circuit is overdamped. i = C·du_C/dt by central difference.
        var response = new RlcStepResponse(100, 1e-3, 10e-6, 10);
        double time = 200e-6;
        double step = 1e-9;
        double derivative = (response.CapacitorVoltAt(time + step) - response.CapacitorVoltAt(time - step)) / (2 * step);

        Assert.Equal(DampingCase.Overdamped, response.Case);
        Assert.Equal(10e-6 * derivative, response.CurrentAt(time), 1e-6);
        Assert.Equal(0.98 * 10, response.CapacitorVoltAt(response.SettlingTimeSecond), 1e-6);
    }

    // Nise, Control Systems Engineering, table of the normalized 10 % to 90 % rise time ω_n·T_r over ζ for the
    // underdamped second-order step response. With L = 1 H and C = 1 F, ω₀ = 1 rad/s and R = 2ζ Ω.
    [Theory]
    [InlineData(0.1, 1.104)]
    [InlineData(0.2, 1.203)]
    [InlineData(0.3, 1.321)]
    [InlineData(0.4, 1.463)]
    [InlineData(0.5, 1.638)]
    [InlineData(0.6, 1.854)]
    [InlineData(0.7, 2.126)]
    [InlineData(0.8, 2.467)]
    [InlineData(0.9, 2.883)]
    public void TheRiseTimeMatchesNisesTable(double dampingRatio, double normalizedRiseTime)
    {
        var response = new RlcStepResponse(2 * dampingRatio, 1, 1, 1);

        // The table has three decimals, so it may be off by 0.0005.
        Assert.Equal(normalizedRiseTime, response.RiseTimeSecond, 6e-4);
    }

    [Fact]
    public void TheExactSettlingTimeLiesBelowOgatasEstimate()
    {
        // Ogata, Modern Control Engineering, example 5-1: ζ = 0.6, ω_n = 5 rad/s, σ = ζ·ω_n = 3 1/s. Ogata estimates
        // the 2 % settling time as 4/σ = 1.33 s. The envelope e^(−σt)/√(1 − ζ²) = 0.02 gives −ln(0.016)/3 = 1.3784 s.
        // Worked by hand: M_p = 9.48 % and M_p² = 0.90 %, so the first peak at t_p = 0.785 s is the last one outside
        // the band. After it u_C falls through 102 % at 1.18860 s, found by bisection on u_C(t) = 1.02 V.
        var response = new RlcStepResponse(6, 1, 0.04, 1);

        Assert.Equal(1.18860, response.SettlingTimeSecond, 1e-5);
        Assert.Equal(1.02, response.CapacitorVoltAt(response.SettlingTimeSecond), 1e-9);
        Assert.True(response.SettlingTimeSecond < 4.0 / 3);
    }

    [Fact]
    public void TheCriticallyDampedResponseHasItsKnownTimes()
    {
        // Worked by hand with x = ω₀·t and u_C/U = 1 − (1 + x)·e^(−x): 10 % at x = 0.53181, 90 % at x = 3.88972,
        // 98 % at x = 5.83392. So the rise time is 3.35791/ω₀. Here L = 1 mH, C = 10 µF, ω₀ = 10⁴ rad/s, R = 20 Ω.
        // The current U/L·t·e^(−αt) peaks at t = 1/α = 100 µs with 2U/(R·e) = 2 / (20 · 2.71828) A = 36.788 mA.
        var response = new RlcStepResponse(20, 1e-3, 10e-6, 1);

        Assert.Equal(3.35791e-4, response.RiseTimeSecond, 1e-9);
        Assert.Equal(5.83392e-4, response.SettlingTimeSecond, 1e-9);
        Assert.Equal(100e-6, response.PeakCurrentTimeSecond, 1e-12);
        Assert.Equal(36.7879e-3, response.PeakCurrentAmpere, 1e-7);
    }

    [Fact]
    public void TheOverdampedCurrentPeaksWhereBothExponentialsHaveEqualSlope()
    {
        // Worked by hand: R = 100 Ω, L = 1 mH, C = 10 µF, U = 10 V. α = 5·10⁴ 1/s, ω₀ = 10⁴ rad/s,
        // s₁,₂ = −α ± √(α² − ω₀²) = −1010.21 1/s and −98989.79 1/s.
        // t = ln(s₂/s₁) / (s₁ − s₂) = ln(97.990) / 97979.59 1/s = 46.794 µs.
        // i = U/L · (e^(s₁t) − e^(s₂t)) / (s₁ − s₂) = 10⁴ A/s · (0.95384 − 0.00973) / 97979.59 1/s = 96.356 mA.
        var response = new RlcStepResponse(100, 1e-3, 10e-6, 10);

        Assert.Equal(46.7941e-6, response.PeakCurrentTimeSecond, 1e-10);
        Assert.Equal(96.3562e-3, response.PeakCurrentAmpere, 1e-7);
    }

    [Fact]
    public void TheFirstOrderRiseAndSettlingTimesAreMultiplesOfTau()
    {
        // Worked by hand: 10 % to 90 % takes τ·ln(0.9/0.1) = 2.19722·τ. The last 2 % are reached after τ·ln 50 = 3.91202·τ.
        var charge = new FirstOrderTransient(FirstOrderCircuit.Rc, 1e3, 1e-6, 10, 0);

        Assert.Equal(2.19722e-3, charge.TimeToReach(9)!.Value - charge.TimeToReach(1)!.Value, 1e-8);
        Assert.Equal(3.91202e-3, charge.TimeToReach(9.8)!.Value, 1e-8);
    }
}

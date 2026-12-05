using System.Numerics;
using EeCalc.Core;

namespace EeCalc.Core.Tests;

public class ThreePhaseTests
{
    [Fact]
    public void TheSameImpedanceTakesThreeTimesThePowerInDelta()
    {
        // 400 V, Z = 8 + j6 Ω: star 230.9 V / 10 Ω = 23.09 A, P = 3·23.09²·8 = 12.8 kW.
        // Delta: 400 V / 10 Ω = 40 A per impedance, 69.28 A per line, 38.4 kW.
        var star = new BalancedLoad(400, new Complex(8, 6), ThreePhaseConnection.Star);
        var delta = new BalancedLoad(400, new Complex(8, 6), ThreePhaseConnection.Delta);

        Assert.Equal(23.094, star.LineCurrentAmpere, 1e-3);
        Assert.Equal(12.8e3, star.Power.ActiveWatt, 1e-6);
        Assert.Equal(9.6e3, star.Power.ReactiveVar, 1e-6);
        Assert.Equal(69.282, delta.LineCurrentAmpere, 1e-3);
        Assert.Equal(38.4e3, delta.Power.ActiveWatt, 1e-6);
    }

    [Fact]
    public void ThePowerAgreesWithRootThreeUiCosPhi()
    {
        var load = new BalancedLoad(400, new Complex(8, 6), ThreePhaseConnection.Delta);

        Assert.Equal(Math.Sqrt(3) * 400 * load.LineCurrentAmpere * 0.8, load.Power.ActiveWatt, 1e-6);
        Assert.Equal(load.LineCurrentAmpere, load.LineCurrents()[1].Magnitude, 1e-9);
    }

    [Fact]
    public void AMeasurementGivesTheImpedanceBack()
    {
        Complex impedance = BalancedLoad.ImpedanceFromMeasurement(400, 23.094011, 0.8, Reactivity.Inductive, ThreePhaseConnection.Star);

        Assert.Equal(8, impedance.Real, 1e-5);
        Assert.Equal(6, impedance.Imaginary, 1e-5);
    }

    [Fact]
    public void ThePhaseSequenceIndicatorGivesTheTextbookVoltages()
    {
        // The classic phase sequence indicator: a capacitor in L1 and two equal lamps in L2 and L3, X_C = R,
        // star without neutral. The lamp in L2 gets 1.496 times the phase voltage, the one in L3 only 0.401 times.
        // Worked by hand with U_ph = 1 and Y₁ = j/R, Y₂ = Y₃ = 1/R:
        // U_N'N = (j + a² + a) / (2 + j) = (−1 + j) / (2 + j) = −0.2 + j0.6.
        // |a² − U_N'N| = |−0.3 − j1.466| = 1.4964 and |a − U_N'N| = |−0.3 + j0.266| = 0.4010.
        double phaseVolt = 400 / Math.Sqrt(3);
        var load = new UnbalancedLoad(400, [new Complex(0, -100), new Complex(100, 0), new Complex(100, 0)], UnbalancedConnection.StarWithoutNeutral);

        Assert.Equal(1.4964, load.LoadVoltages[1].Magnitude / phaseVolt, 1e-4);
        Assert.Equal(0.4010, load.LoadVoltages[2].Magnitude / phaseVolt, 1e-4);
        Assert.Equal(0, (load.LineCurrents[0] + load.LineCurrents[1] + load.LineCurrents[2]).Magnitude, 1e-9);
    }

    [Fact]
    public void EqualLoadsNeedNoNeutralCurrent()
    {
        var load = new UnbalancedLoad(400, [new Complex(10, 0), new Complex(10, 0), new Complex(10, 0)], UnbalancedConnection.StarWithNeutral);

        Assert.Equal(0, load.NeutralCurrent.Magnitude, 1e-9);
    }

    [Fact]
    public void ASingleLoadSendsItsWholeCurrentThroughTheNeutral()
    {
        var load = new UnbalancedLoad(400, [new Complex(23.094011, 0), null, null], UnbalancedConnection.StarWithNeutral);

        Assert.Equal(10, load.NeutralCurrent.Magnitude, 1e-5);
    }

    [Fact]
    public void ADeltaLineCurrentIsTheDifferenceOfTwoPhaseCurrents()
    {
        // Only Z₁₂ = 40 Ω: 10 A flow in L1 and back in L2, L3 carries nothing.
        var load = new UnbalancedLoad(400, [new Complex(40, 0), null, null], UnbalancedConnection.Delta);

        Assert.Equal(10, load.LineCurrents[0].Magnitude, 1e-9);
        Assert.Equal(10, load.LineCurrents[1].Magnitude, 1e-9);
        Assert.Equal(0, load.LineCurrents[2].Magnitude, 1e-9);
        Assert.Equal(4000, load.TotalPower.Real, 1e-6);
    }

    [Fact]
    public void TheTransformerMovesTheImpedanceWithTheSquareOfTheRatio()
    {
        // ü = 230 V / 23 V = 10, so an 8 Ω load appears as 100 · 8 Ω = 800 Ω on the primary side.
        var transformer = new Transformer(PhaseSystem.SinglePhase, 100, 230, 23, 5, 2, 1);

        Assert.Equal(800, transformer.PrimaryOhm(8), 1e-9);
    }

    [Fact]
    public void TheRatedDataOfADistributionTransformerGiveItsCurrents()
    {
        // IEC 60076-1 defines the rated current of a three-phase winding as S_r / (√3·U_r).
        // 630 kVA, 20 kV / 400 V, u_k = 6 %: I_2r = 630 kVA / (√3·400 V) = 909.3 A, I_k = I_r / 0.06 = 15.16 kA.
        var transformer = new Transformer(PhaseSystem.ThreePhase, 630e3, 20e3, 400, 6, 6500, 1300);

        Assert.Equal(909.33, transformer.SecondaryRatedAmpere, 0.01);
        Assert.Equal(15155.4, transformer.ShortCircuitCurrent(transformer.SecondaryRatedAmpere), 0.1);
        Assert.Equal(1.0317, transformer.ResistivePercent, 1e-4);
        Assert.Equal(0.06 * 400 * 400 / 630e3, transformer.ReferredOhm(6, 400), 1e-12);
    }

    [Fact]
    public void TheVoltageDropAgreesWithTheApproximationOfIec60076()
    {
        // IEC 60076-1: u = a + b²/200 in percent, a = β(u_r cos φ + u_x sin φ), b = β(u_x cos φ − u_r sin φ).
        var transformer = new Transformer(PhaseSystem.ThreePhase, 630e3, 20e3, 400, 6, 6500, 1300);
        double ur = transformer.ResistivePercent;
        double ux = transformer.ReactivePercent;
        double a = ur * 0.8 + ux * 0.6;
        double b = ux * 0.8 - ur * 0.6;

        Assert.Equal(a + b * b / 200, transformer.VoltageDropPercent(1, 0.8, Reactivity.Inductive), 0.005);
    }

    [Fact]
    public void TheEfficiencyPeaksWhereBothLossesAreEqual()
    {
        var transformer = new Transformer(PhaseSystem.ThreePhase, 630e3, 20e3, 400, 6, 6500, 1300);
        double best = transformer.LoadFactorOfMaximumEfficiency;

        Assert.Equal(Math.Sqrt(0.2), best, 1e-12);
        Assert.True(transformer.Efficiency(best, 1) > transformer.Efficiency(best * 1.1, 1));
        Assert.True(transformer.Efficiency(best, 1) > transformer.Efficiency(best * 0.9, 1));
        Assert.Equal(630e3 / (630e3 + 1300 + 6500), transformer.Efficiency(1, 1), 1e-12);
    }

    [Fact]
    public void TheStandardSystemsHaveTheirLineToNeutralVoltage()
    {
        // IEC 60038 lists the three-phase systems 230/400 V and 400/690 V.
        // U_ph = U/√3: 400 V / √3 = 230.94 V and 690 V / √3 = 398.37 V, which the standard rounds to 230 V and 400 V.
        Assert.Equal(230.940, ThreePhaseSupply.PhaseVoltages(400)[0].Magnitude, 1e-3);
        Assert.Equal(398.372, ThreePhaseSupply.PhaseVoltages(690)[0].Magnitude, 1e-3);
        Assert.Equal(230, ThreePhaseSupply.PhaseVoltages(400)[0].Magnitude, 1.0);
        Assert.Equal(400, ThreePhaseSupply.PhaseVoltages(690)[0].Magnitude, 2.0);
    }

    [Fact]
    public void TheTransformerImpedanceAgreesWithIec60909()
    {
        // IEC 60909-0 gives the impedance of a two-winding transformer as Z_T = u_kr·U_rT²/S_rT,
        // R_T = P_krT/(3·I_rT²) and X_T = √(Z_T² − R_T²).
        // 630 kVA, 400 V, u_kr = 6 %, P_krT = 6.5 kW, worked by hand:
        // Z_T = 0.06·(400 V)²/630 kVA = 15.2381 mΩ, R_T = 6500 W/(3·(909.327 A)²) = 2.62031 mΩ,
        // X_T = √(15.2381² − 2.62031²) mΩ = 15.0111 mΩ. On the 20 kV side, Z_T = 0.06·(20 kV)²/630 kVA = 38.0952 Ω.
        var transformer = new Transformer(PhaseSystem.ThreePhase, 630e3, 20e3, 400, 6, 6500, 1300);
        double ratedAmpere = transformer.SecondaryRatedAmpere;

        Assert.Equal(15.2381e-3, transformer.ReferredOhm(6, 400), 15.2381e-3 * 1e-5);
        Assert.Equal(6500 / (3 * ratedAmpere * ratedAmpere), transformer.ReferredOhm(transformer.ResistivePercent, 400), 1e-12);
        Assert.Equal(2.62031e-3, transformer.ReferredOhm(transformer.ResistivePercent, 400), 2.62031e-3 * 1e-5);
        Assert.Equal(15.0111e-3, transformer.ReferredOhm(transformer.ReactivePercent, 400), 15.0111e-3 * 1e-5);
        Assert.Equal(38.0952, transformer.ReferredOhm(6, 20e3), 38.0952 * 1e-5);
    }

    [Fact]
    public void TheStarConnectionDrawsAThirdOfTheDeltaLineCurrent()
    {
        // Star-delta start, worked by hand with Z = 8 + j6 Ω on 400 V:
        // star I = 230.94 V / 10 Ω = 23.094 A, delta I = √3 · 400 V / 10 Ω = 69.282 A, ratio 1/3.
        var star = new BalancedLoad(400, new Complex(8, 6), ThreePhaseConnection.Star);
        var delta = new BalancedLoad(400, new Complex(8, 6), ThreePhaseConnection.Delta);

        Assert.Equal(1.0 / 3, star.LineCurrentAmpere / delta.LineCurrentAmpere, 1e-12);
        Assert.Equal(1.0 / 3, star.Power.ApparentVoltAmpere / delta.Power.ApparentVoltAmpere, 1e-12);
    }

    [Fact]
    public void ResistorCapacitorAndInductorOfEqualSizeLoadTheNeutralWithOnePlusRootThreeTimesTheLineCurrent()
    {
        // With neutral, R in L1, C in L2 and L in L3, all with |Z| = 10 Ω. Worked by hand with a = 1∠120°:
        // I_N = (U_ph/R)·(1 + a²/(−j) + a/j) = (U_ph/R)·(1 + j(a² − a)) = (U_ph/R)·(1 + √3).
        // So I_N = 23.094 A · 2.732 = 63.094 A, while each line carries 23.094 A.
        var load = new UnbalancedLoad(400, [new Complex(10, 0), new Complex(0, -10), new Complex(0, 10)], UnbalancedConnection.StarWithNeutral);

        Assert.Equal(63.0940, load.NeutralCurrent.Magnitude, 1e-4);
        Assert.Equal(400 / Math.Sqrt(3) / 10 * (1 + Math.Sqrt(3)), load.NeutralCurrent.Magnitude, 1e-9);
        Assert.All(load.LineCurrents, current => Assert.Equal(23.0940, current.Magnitude, 1e-4));
    }

    [Theory]
    [InlineData(UnbalancedConnection.StarWithoutNeutral)]
    [InlineData(UnbalancedConnection.Delta)]
    public void TwoWattmetersMeasureTheWholePowerOfAThreeWireLoad(UnbalancedConnection connection)
    {
        // Two-wattmeter method (Aron) for three wires: P = Re(U₁₃·I₁* + U₂₃·I₂*), because I₃ = −I₁ − I₂.
        // It holds for any load, so the sum of the powers in the impedances must agree.
        var load = new UnbalancedLoad(400, [new Complex(10, 0), new Complex(20, 10), new Complex(5, -5)], connection);
        Complex[] phase = ThreePhaseSupply.PhaseVoltages(400);
        Complex u13 = phase[0] - phase[2];
        Complex u23 = phase[1] - phase[2];

        double aron = (u13 * Complex.Conjugate(load.LineCurrents[0]) + u23 * Complex.Conjugate(load.LineCurrents[1])).Real;
        double reactive = (u13 * Complex.Conjugate(load.LineCurrents[0]) + u23 * Complex.Conjugate(load.LineCurrents[1])).Imaginary;

        Assert.Equal(aron, load.TotalPower.Real, Math.Abs(aron) * 1e-9);
        Assert.Equal(reactive, load.TotalPower.Imaginary, Math.Abs(reactive) * 1e-9);
    }

    [Theory]
    [InlineData(1.0, 6.0)]
    [InlineData(0.5, 3.0)]
    public void TheVoltageDropEqualsBetaTimesUkWhenTheLoadAngleMatchesTheShortCircuitAngle(double loadFactor, double expectedPercent)
    {
        // Worked by hand from U₂₀ = U₂ + Z_k·I: with cos φ = u_r/u_k and sin φ = u_x/u_k (inductive),
        // a = β·(u_r² + u_x²)/u_k = β·u_k and b = β·(u_x·u_r − u_r·u_x)/u_k = 0.
        // So the drop is 1 − (√(1 − 0) − β·u_k) = β·u_k exactly. This is the largest drop for any cos φ.
        var transformer = new Transformer(PhaseSystem.ThreePhase, 630e3, 20e3, 400, 6, 6500, 1300);
        double powerFactor = transformer.ResistivePercent / transformer.ShortCircuitPercent;

        Assert.Equal(expectedPercent, transformer.VoltageDropPercent(loadFactor, powerFactor, Reactivity.Inductive), 1e-9);
        Assert.True(transformer.VoltageDropPercent(loadFactor, 0.8, Reactivity.Inductive) < expectedPercent);
        Assert.True(transformer.VoltageDropPercent(loadFactor, 0.1, Reactivity.Inductive) < expectedPercent);
    }

    [Fact]
    public void TheEfficiencyOfTheCardDefaultIsWorkedByHand()
    {
        // 630 kVA, P_k = 6.5 kW, P₀ = 940 W, β = 0.75, cos φ = 0.9, worked by hand:
        // P₂ = 0.75 · 630 kVA · 0.9 = 425.25 kW, losses = 940 W + 0.75² · 6500 W = 4596.25 W,
        // η = 425250 / 429846.25 = 98.9307 %.
        var transformer = new Transformer(PhaseSystem.ThreePhase, 630e3, 20e3, 400, 6, 6500, 940);

        Assert.Equal(4596.25, transformer.TotalLossWatt(0.75), 1e-9);
        Assert.Equal(0.989307, transformer.Efficiency(0.75, 0.9), 1e-6);
    }
}

using System.Numerics;
using EeCalc.Core;

namespace EeCalc.Core.Tests;

/// <summary>
/// Every select option of the three-phase cards at the core level: star and delta of the balanced load, Z, a measurement
/// or an active power as input, inductive and capacitive, the three connections of the unbalanced load with open phases and
/// a neutral impedance, and single-phase and three-phase transformers with voltage factor, supply power and the load given
/// as β, S₂ or I₂. Also the edge cases: zero, very small and very large values, the switch points and the exceptions for
/// invalid input.
/// </summary>
public class ThreePhaseOptionTests
{
    private static readonly double PhaseVolt = 400 / Math.Sqrt(3);

    private static void AssertPhasor(Complex expected, Complex actual, double tolerance)
    {
        Assert.True((expected - actual).Magnitude <= tolerance, $"Expected {expected}, got {actual}.");
    }

    private static Transformer DistributionTransformer() => new(PhaseSystem.ThreePhase, 630e3, 20e3, 400, 6, 6500, 1300);

    // Supply

    [Fact]
    public void ThePhaseVoltagesFollowTheSequenceL1L2L3()
    {
        // U_L1N at 0°, U_L2N at −120°, U_L3N at +120°, each 400 V/√3 = 230.94 V.
        Complex[] phase = ThreePhaseSupply.PhaseVoltages(400);

        Assert.All(phase, voltage => Assert.Equal(PhaseVolt, voltage.Magnitude, 1e-9));
        Assert.Equal(0, Phasor.AngleDegree(phase[0]), 1e-9);
        Assert.Equal(-120, Phasor.AngleDegree(phase[1]), 1e-9);
        Assert.Equal(120, Phasor.AngleDegree(phase[2]), 1e-9);
        AssertPhasor(Complex.Zero, phase[0] + phase[1] + phase[2], 1e-9);
    }

    [Fact]
    public void TheLineVoltagesHaveTheLineMagnitudeAndLeadTheirPhaseVoltageBy30Degrees()
    {
        // U₁₂ = U_1N − U_2N = √3·U_ph∠30°, U₂₃ at −90° and U₃₁ at 150°.
        Complex[] line = ThreePhaseSupply.LineVoltages(400);

        Assert.All(line, voltage => Assert.Equal(400, voltage.Magnitude, 1e-9));
        Assert.Equal(30, Phasor.AngleDegree(line[0]), 1e-9);
        Assert.Equal(-90, Phasor.AngleDegree(line[1]), 1e-9);
        Assert.Equal(150, Phasor.AngleDegree(line[2]), 1e-9);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-400)]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    public void TheSupplyRejectsAVoltageThatIsNotPositiveAndFinite(double lineVolt)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => ThreePhaseSupply.PhaseVoltages(lineVolt));
    }

    // Balanced load: connection

    [Theory]
    [InlineData(ThreePhaseConnection.Star, 230.940108, 23.0940108, 23.0940108)]
    [InlineData(ThreePhaseConnection.Delta, 400, 40, 69.2820323)]
    public void EachConnectionGivesItsPhaseVoltageAndLineCurrent(
        ThreePhaseConnection connection, double phaseVolt, double phaseAmpere, double lineAmpere)
    {
        // Z = 8 + j6 Ω, |Z| = 10 Ω on 400 V. Star: U_ph = 230.94 V, I = 23.094 A.
        // Delta: U_ph = 400 V, I_ph = 40 A, I = √3·40 A = 69.282 A.
        var load = new BalancedLoad(400, new Complex(8, 6), connection);

        Assert.Equal(phaseVolt, load.PhaseVolt, 1e-6);
        Assert.Equal(phaseAmpere, load.PhaseCurrent.Magnitude, 1e-6);
        Assert.Equal(lineAmpere, load.LineCurrentAmpere, 1e-6);
        Assert.Equal(Math.Sqrt(3) * 400 * lineAmpere, load.Power.ApparentVoltAmpere, 1e-3);
    }

    [Theory]
    [InlineData(ThreePhaseConnection.Star, 23.0940108)]
    [InlineData(ThreePhaseConnection.Delta, 69.2820323)]
    public void TheLineCurrentsLagTheirPhaseVoltagesByPhiInBothConnections(ThreePhaseConnection connection, double lineAmpere)
    {
        // φ = atan(6/8) = 36.87°. Seen from the lines, a delta of Z is a star of Z/3, so I_L1 = U_L1N/(Z/3) lies at −36.87°
        // just like in star. I_L2 lies at −156.87° and I_L3 at 83.13°.
        var load = new BalancedLoad(400, new Complex(8, 6), connection);
        Complex[] currents = load.LineCurrents();
        double phi = Phasor.ToDegree(Math.Atan2(6, 8));

        Assert.All(currents, current => Assert.Equal(lineAmpere, current.Magnitude, 1e-6));
        Assert.Equal(-phi, Phasor.AngleDegree(currents[0]), 1e-9);
        Assert.Equal(-120 - phi, Phasor.AngleDegree(currents[1]), 1e-9);
        Assert.Equal(120 - phi, Phasor.AngleDegree(currents[2]), 1e-9);
        AssertPhasor(Complex.Zero, currents[0] + currents[1] + currents[2], 1e-9);
    }

    [Theory]
    [InlineData(10, 16000)]
    [InlineData(-10, -16000)]
    public void APureReactanceTakesOnlyReactivePower(double reactanceOhm, double expectedVar)
    {
        // Star, Z = ±j10 Ω: Q = 3·U_ph²/X = 400²/10 = 16 kvar, positive for an inductor and negative for a capacitor.
        var load = new BalancedLoad(400, new Complex(0, reactanceOhm), ThreePhaseConnection.Star);

        Assert.Equal(0, load.Power.ActiveWatt, 1e-9);
        Assert.Equal(expectedVar, load.Power.ReactiveVar, 1e-6);
        Assert.Equal(0, load.Power.PowerFactor, 1e-12);
        Assert.Equal(Math.Sign(reactanceOhm) * 90, load.Power.AngleDegree, 1e-9);
    }

    [Fact]
    public void ACapacitiveLoadHasANegativeAngleAndReactivePower()
    {
        // Z = 8 − j6 Ω: φ = −36.87°, Q = −9.6 kvar in star, P = 12.8 kW as for 8 + j6 Ω.
        var load = new BalancedLoad(400, new Complex(8, -6), ThreePhaseConnection.Star);

        Assert.Equal(12.8e3, load.Power.ActiveWatt, 1e-6);
        Assert.Equal(-9.6e3, load.Power.ReactiveVar, 1e-6);
        Assert.Equal(-36.8699, load.Power.AngleDegree, 1e-4);
        Assert.Equal(0.8, load.Power.PowerFactor, 1e-12);
    }

    [Theory]
    [InlineData(1e6, 1e-6)]
    [InlineData(1e-3, 1e6)]
    public void VeryLargeAndVerySmallValuesKeepTheirRelativePrecision(double lineVolt, double ohm)
    {
        // Star: I = U/(√3·R), P = U²/R. 1 MV on 1 µΩ gives 5.7735e11 A and 1e18 W. 1 mV on 1 MΩ gives 5.7735e-10 A and 1e-12 W.
        var load = new BalancedLoad(lineVolt, new Complex(ohm, 0), ThreePhaseConnection.Star);
        double expectedAmpere = lineVolt / Math.Sqrt(3) / ohm;
        double expectedWatt = lineVolt * lineVolt / ohm;

        Assert.Equal(expectedAmpere, load.LineCurrentAmpere, expectedAmpere * 1e-12);
        Assert.Equal(expectedWatt, load.Power.ActiveWatt, expectedWatt * 1e-12);
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(-1, 1)]
    [InlineData(double.NaN, 1)]
    [InlineData(double.PositiveInfinity, 0)]
    public void TheBalancedLoadRejectsAnImpedanceThatIsZeroActiveOrNotFinite(double real, double imaginary)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new BalancedLoad(400, new Complex(real, imaginary), ThreePhaseConnection.Star));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-400)]
    [InlineData(double.NaN)]
    public void TheBalancedLoadRejectsAVoltageThatIsNotPositive(double lineVolt)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new BalancedLoad(lineVolt, new Complex(8, 6), ThreePhaseConnection.Delta));
    }

    // Balanced load: given as line current and cos φ

    [Theory]
    [InlineData(ThreePhaseConnection.Star, Reactivity.Inductive, 8, 6)]
    [InlineData(ThreePhaseConnection.Star, Reactivity.Capacitive, 8, -6)]
    [InlineData(ThreePhaseConnection.Delta, Reactivity.Inductive, 24, 18)]
    [InlineData(ThreePhaseConnection.Delta, Reactivity.Capacitive, 24, -18)]
    public void AMeasurementGivesTheImpedanceForEachConnectionAndLoadType(
        ThreePhaseConnection connection, Reactivity reactivity, double real, double imaginary)
    {
        // 400 V, 23.094 A, cos φ = 0.8: star |Z| = 230.94 V / 23.094 A = 10 Ω, delta |Z| = 3·10 Ω = 30 Ω.
        // Inductive φ = +36.87°, capacitive φ = −36.87°.
        Complex impedance = BalancedLoad.ImpedanceFromMeasurement(400, 400 / Math.Sqrt(3) / 10, 0.8, reactivity, connection);

        Assert.Equal(real, impedance.Real, 1e-9);
        Assert.Equal(imaginary, impedance.Imaginary, 1e-9);
    }

    [Theory]
    [InlineData(ThreePhaseConnection.Star, Reactivity.Inductive)]
    [InlineData(ThreePhaseConnection.Star, Reactivity.Capacitive)]
    [InlineData(ThreePhaseConnection.Delta, Reactivity.Inductive)]
    [InlineData(ThreePhaseConnection.Delta, Reactivity.Capacitive)]
    public void TheImpedanceFromAMeasurementTakesTheMeasuredCurrentAgain(ThreePhaseConnection connection, Reactivity reactivity)
    {
        Complex impedance = BalancedLoad.ImpedanceFromMeasurement(690, 12.5, 0.85, reactivity, connection);
        var load = new BalancedLoad(690, impedance, connection);

        Assert.Equal(12.5, load.LineCurrentAmpere, 1e-9);
        Assert.Equal(0.85, load.Power.PowerFactor, 1e-12);
        Assert.Equal(reactivity == Reactivity.Inductive ? 1 : -1, Math.Sign(load.Power.ReactiveVar));
        Assert.Equal(Math.Sqrt(3) * 690 * 12.5 * 0.85, load.Power.ActiveWatt, 1e-6);
    }

    [Theory]
    [InlineData(Reactivity.Inductive)]
    [InlineData(Reactivity.Capacitive)]
    public void CosPhiOneGivesAPureResistanceForBothLoadTypes(Reactivity reactivity)
    {
        Complex impedance = BalancedLoad.ImpedanceFromMeasurement(400, 10, 1, reactivity, ThreePhaseConnection.Star);

        Assert.Equal(PhaseVolt / 10, impedance.Real, 1e-9);
        Assert.Equal(0, impedance.Imaginary, 1e-12);
    }

    [Theory]
    [InlineData(400, 10, 1.01)]
    [InlineData(400, 10, -0.8)]
    [InlineData(400, 10, double.NaN)]
    [InlineData(400, 0, 0.8)]
    [InlineData(0, 10, 0.8)]
    public void AMeasurementOutsideTheValidRangeIsRejected(double lineVolt, double lineAmpere, double powerFactor)
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => BalancedLoad.ImpedanceFromMeasurement(lineVolt, lineAmpere, powerFactor, Reactivity.Inductive, ThreePhaseConnection.Star));
    }

    // Unbalanced load: connection

    [Theory]
    [InlineData(UnbalancedConnection.StarWithNeutral, ThreePhaseConnection.Star)]
    [InlineData(UnbalancedConnection.StarWithoutNeutral, ThreePhaseConnection.Star)]
    [InlineData(UnbalancedConnection.Delta, ThreePhaseConnection.Delta)]
    public void EqualImpedancesGiveTheBalancedResultInEveryConnection(UnbalancedConnection connection, ThreePhaseConnection balanced)
    {
        var unbalanced = new UnbalancedLoad(400, [new Complex(8, 6), new Complex(8, 6), new Complex(8, 6)], connection);
        var reference = new BalancedLoad(400, new Complex(8, 6), balanced);
        Complex[] expected = reference.LineCurrents();

        for (int index = 0; index < 3; index++)
        {
            AssertPhasor(expected[index], unbalanced.LineCurrents[index], 1e-9);
        }

        AssertPhasor(reference.ApparentPower, unbalanced.TotalPower, reference.ApparentPower.Magnitude * 1e-9);
        AssertPhasor(Complex.Zero, unbalanced.NeutralCurrent, 1e-9);
        AssertPhasor(Complex.Zero, unbalanced.StarPointShift, 1e-9);
    }

    [Theory]
    [InlineData(UnbalancedConnection.StarWithoutNeutral)]
    [InlineData(UnbalancedConnection.Delta)]
    public void AThreeWireLoadHasNoNeutralCurrent(UnbalancedConnection connection)
    {
        var load = new UnbalancedLoad(400, [new Complex(10, 0), new Complex(20, 0), null], connection);

        Assert.Equal(Complex.Zero, load.NeutralCurrent);
        AssertPhasor(Complex.Zero, load.LineCurrents[0] + load.LineCurrents[1] + load.LineCurrents[2], 1e-9);
    }

    [Theory]
    [InlineData(UnbalancedConnection.StarWithNeutral)]
    [InlineData(UnbalancedConnection.Delta)]
    public void OnlyTheStarWithoutNeutralShiftsTheStarPoint(UnbalancedConnection connection)
    {
        var load = new UnbalancedLoad(400, [new Complex(10, 0), new Complex(20, 0), new Complex(0, 5)], connection);

        Assert.Equal(Complex.Zero, load.StarPointShift);
    }

    [Fact]
    public void WithNeutralEachImpedanceSeesItsLineToNeutralVoltage()
    {
        // I₁ = 230.94 V / 10 Ω = 23.094 A, I₂ = 230.94 V / 20 Ω = 11.547 A, L3 open.
        // I_N = I₁ + I₂ = 23.094∠0° + 11.547∠−120° = 17.32 − j10 A, |I_N| = 20 A.
        var load = new UnbalancedLoad(400, [new Complex(10, 0), new Complex(20, 0), null], UnbalancedConnection.StarWithNeutral);

        Assert.Equal(23.0940, load.LineCurrents[0].Magnitude, 1e-4);
        Assert.Equal(11.5470, load.LineCurrents[1].Magnitude, 1e-4);
        Assert.Equal(0, load.LineCurrents[2].Magnitude, 1e-12);
        Assert.Equal(20, load.NeutralCurrent.Magnitude, 1e-9);
    }

    [Fact]
    public void WithoutNeutralAnOpenPhasePutsTheOtherTwoInSeriesAcrossTheLineVoltage()
    {
        // L3 open: Z₁ = 10 Ω and Z₂ = 20 Ω in series across U₁₂ = 400 V. I = 400 V / 30 Ω = 13.333 A.
        // Z₁ gets 133.33 V and Z₂ gets 266.67 V, which is 115 % of 230.94 V. P = 13.333² · 30 Ω = 5333 W.
        var load = new UnbalancedLoad(400, [new Complex(10, 0), new Complex(20, 0), null], UnbalancedConnection.StarWithoutNeutral);

        Assert.Equal(13.3333, load.LineCurrents[0].Magnitude, 1e-4);
        Assert.Equal(133.333, load.LoadVoltages[0].Magnitude, 1e-3);
        Assert.Equal(266.667, load.LoadVoltages[1].Magnitude, 1e-3);
        Assert.Equal(16000.0 / 3, load.TotalPower.Real, 1e-6);
    }

    [Fact]
    public void WithoutNeutralASingleImpedanceCarriesNoCurrent()
    {
        // Millman with Y₂ = Y₃ = 0 puts N' on L1: U_N'N = U_1N. So Z₁ sees 0 V, and the open phases see U₂₁ and U₃₁.
        var load = new UnbalancedLoad(400, [new Complex(10, 0), null, null], UnbalancedConnection.StarWithoutNeutral);

        AssertPhasor(ThreePhaseSupply.PhaseVoltages(400)[0], load.StarPointShift, 1e-9);
        Assert.All(load.LineCurrents, current => Assert.Equal(0, current.Magnitude, 1e-12));
        Assert.Equal(400, load.LoadVoltages[1].Magnitude, 1e-9);
        Assert.Equal(0, load.TotalPower.Magnitude, 1e-12);
    }

    [Theory]
    [InlineData(UnbalancedConnection.StarWithNeutral)]
    [InlineData(UnbalancedConnection.StarWithoutNeutral)]
    [InlineData(UnbalancedConnection.Delta)]
    public void ThreeOpenPhasesCarryNothingInEveryConnection(UnbalancedConnection connection)
    {
        var load = new UnbalancedLoad(400, [null, null, null], connection);

        Assert.All(load.LineCurrents, current => Assert.Equal(Complex.Zero, current));
        Assert.Equal(Complex.Zero, load.NeutralCurrent);
        Assert.Equal(Complex.Zero, load.StarPointShift);
        Assert.Equal(Complex.Zero, load.TotalPower);
    }

    [Fact]
    public void InDeltaTwoImpedancesLoadTheCommonLineWithRootThreeTimesThePhaseCurrent()
    {
        // Z₁₂ = Z₂₃ = 40 Ω, Z₃₁ open: I₁₂ = 10 A∠30°, I₂₃ = 10 A∠−90°. I₂ = I₂₃ − I₁₂ has |I₂| = √3·10 A = 17.32 A.
        // I₁ = I₁₂ and I₃ = −I₂₃ carry 10 A each.
        var load = new UnbalancedLoad(400, [new Complex(40, 0), new Complex(40, 0), null], UnbalancedConnection.Delta);

        Assert.Equal(10, load.LineCurrents[0].Magnitude, 1e-9);
        Assert.Equal(Math.Sqrt(3) * 10, load.LineCurrents[1].Magnitude, 1e-9);
        Assert.Equal(10, load.LineCurrents[2].Magnitude, 1e-9);
        Assert.Equal(8000, load.TotalPower.Real, 1e-6);
    }

    [Fact]
    public void AnInductorTakesExactlyNoActivePower()
    {
        // S = |I|²·Z with Z = j10 Ω has the real part |I|²·0 = 0 without rounding.
        var load = new UnbalancedLoad(400, [new Complex(0, 10), new Complex(10, 0), new Complex(0, -10)], UnbalancedConnection.StarWithoutNeutral);

        Assert.Equal(0, load.PhasePowers[0].Real);
        Assert.Equal(0, load.PhasePowers[2].Real);
        Assert.True(load.PhasePowers[0].Imaginary > 0);
        Assert.True(load.PhasePowers[2].Imaginary < 0);
    }

    // Unbalanced load: resonance of the star point

    [Fact]
    public void EqualInductorAndCapacitorWithoutNeutralAreRejectedAsResonance()
    {
        // Y₁ = 1/(j10 Ω) = −j0.1 S and Y₂ = 1/(−j10 Ω) = +j0.1 S add up to zero, so U_N'N = ΣU·Y / 0.
        Assert.Throws<ArgumentException>(
            () => new UnbalancedLoad(400, [new Complex(0, 10), new Complex(0, -10), null], UnbalancedConnection.StarWithoutNeutral));
    }

    [Theory]
    [InlineData(UnbalancedConnection.StarWithNeutral)]
    [InlineData(UnbalancedConnection.Delta)]
    public void EqualInductorAndCapacitorAreFineWithNeutralAndInDelta(UnbalancedConnection connection)
    {
        // Each impedance sees a fixed voltage, so |I| = 230.94 V / 10 Ω with neutral and 400 V / 10 Ω in delta.
        var load = new UnbalancedLoad(400, [new Complex(0, 10), new Complex(0, -10), null], connection);
        double expected = connection == UnbalancedConnection.Delta ? 40 : PhaseVolt / 10;

        Assert.Equal(expected, load.LoadCurrents[0].Magnitude, 1e-9);
        Assert.Equal(expected, load.LoadCurrents[1].Magnitude, 1e-9);
    }

    [Fact]
    public void NearResonanceTheStarPointShiftsFarButStaysFinite()
    {
        // A third impedance of 1 MΩ leaves ΣY = 1 µS, which is 1e-5 of the largest admittance and above the limit of 1e-12.
        // U_N'N ≈ (−j0.1 S·U_1N + j0.1 S·U_2N) / 1 µS = −j0.1·U₁₂ / 1 µS, so |U_N'N| ≈ 0.1 · 400 V / 1e-6 = 40 MV.
        var load = new UnbalancedLoad(400, [new Complex(0, 10), new Complex(0, -10), new Complex(1e6, 0)], UnbalancedConnection.StarWithoutNeutral);

        Assert.True(Phasor.IsFinite(load.StarPointShift));
        Assert.Equal(40e6, load.StarPointShift.Magnitude, 40e6 * 1e-4);
    }

    // Unbalanced load: invalid input

    [Fact]
    public void TheUnbalancedLoadNeedsExactlyThreeImpedances()
    {
        Assert.Throws<ArgumentException>(() => new UnbalancedLoad(400, [new Complex(10, 0), new Complex(10, 0)], UnbalancedConnection.Delta));
        Assert.Throws<ArgumentException>(
            () => new UnbalancedLoad(400, [new Complex(10, 0), null, null, null], UnbalancedConnection.Delta));
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(-5, 5)]
    [InlineData(double.NaN, 0)]
    [InlineData(10, double.PositiveInfinity)]
    public void TheUnbalancedLoadRejectsAnImpedanceThatIsZeroActiveOrNotFinite(double real, double imaginary)
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => new UnbalancedLoad(400, [new Complex(10, 0), new Complex(real, imaginary), null], UnbalancedConnection.StarWithNeutral));
    }

    [Fact]
    public void TheUnbalancedLoadRejectsAZeroVoltage()
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => new UnbalancedLoad(0, [new Complex(10, 0), null, null], UnbalancedConnection.StarWithNeutral));
    }

    // Transformer: phase system

    [Theory]
    [InlineData(PhaseSystem.SinglePhase, 43.4782609, 434.782609)]
    [InlineData(PhaseSystem.ThreePhase, 25.1021856, 251.021856)]
    public void EachPhaseSystemGivesItsRatedCurrents(PhaseSystem system, double primaryAmpere, double secondaryAmpere)
    {
        // 10 kVA, 230 V / 23 V. Single-phase: I = S/U = 43.478 A and 434.78 A. Three-phase: I = S/(√3·U) = 25.102 A and 251.02 A.
        var transformer = new Transformer(system, 10e3, 230, 23, 4, 200, 50);

        Assert.Equal(primaryAmpere, transformer.PrimaryRatedAmpere, primaryAmpere * 1e-8);
        Assert.Equal(secondaryAmpere, transformer.SecondaryRatedAmpere, secondaryAmpere * 1e-8);
        Assert.Equal(10, transformer.Ratio, 1e-12);
    }

    [Theory]
    [InlineData(PhaseSystem.SinglePhase)]
    [InlineData(PhaseSystem.ThreePhase)]
    public void TheShortCircuitImpedanceDependsOnlyOnTheRatedData(PhaseSystem system)
    {
        // Z_k = u_k·U²/S_r = 0.04 · (23 V)² / 10 kVA = 2.116 mΩ in both systems. I_k = I_r / 0.04 = 25·I_r.
        var transformer = new Transformer(system, 10e3, 230, 23, 4, 200, 50);

        Assert.Equal(2.116e-3, transformer.ReferredOhm(4, 23), 1e-12);
        Assert.Equal(25 * transformer.SecondaryRatedAmpere, transformer.ShortCircuitCurrent(transformer.SecondaryRatedAmpere), 1e-9);
        Assert.Equal(2, transformer.ResistivePercent, 1e-12);
        Assert.Equal(Math.Sqrt(12), transformer.ReactivePercent, 1e-12);
    }

    // Transformer: load type

    [Fact]
    public void AtCosPhiOneBothLoadTypesGiveTheSameDrop()
    {
        var transformer = DistributionTransformer();

        Assert.Equal(
            transformer.VoltageDropPercent(1, 1, Reactivity.Inductive),
            transformer.VoltageDropPercent(1, 1, Reactivity.Capacitive),
            1e-12);
    }

    [Fact]
    public void ACapacitiveLoadRaisesTheVoltage()
    {
        // IEC 60076-1 approximation with u_r = 1.0317 %, u_x = 5.9106 %, β = 1, cos φ = 0.8 capacitive (sin φ = −0.6):
        // a = 1.0317·0.8 − 5.9106·0.6 = −2.7210 %, b = 5.9106·0.8 + 1.0317·0.6 = 5.3476 %, u = a + b²/200 = −2.5780 %.
        var transformer = DistributionTransformer();
        double ur = transformer.ResistivePercent;
        double ux = transformer.ReactivePercent;
        double a = ur * 0.8 - ux * 0.6;
        double b = ux * 0.8 + ur * 0.6;
        double drop = transformer.VoltageDropPercent(1, 0.8, Reactivity.Capacitive);

        Assert.True(drop < 0);
        Assert.Equal(a + b * b / 200, drop, 0.005);
        Assert.Equal(-2.578, drop, 1e-3);
    }

    [Fact]
    public void AtTheCapacitiveSwitchPointOnlyTheSecondOrderTermIsLeft()
    {
        // Worked by hand: with cos φ = u_x/u_k and sin φ = −u_r/u_k (capacitive), a = β·(u_r·u_x − u_x·u_r)/u_k = 0
        // and b = β·(u_x² + u_r²)/u_k = β·u_k. So the drop is 1 − √(1 − (β·u_k)²) = 1 − √(1 − 0.06²) = 0.18016 %.
        // A slightly lower cos φ turns it into a rise.
        var transformer = DistributionTransformer();
        double powerFactor = transformer.ReactivePercent / transformer.ShortCircuitPercent;

        Assert.Equal((1 - Math.Sqrt(1 - 0.06 * 0.06)) * 100, transformer.VoltageDropPercent(1, powerFactor, Reactivity.Capacitive), 1e-9);
        Assert.Equal(0.180162, transformer.VoltageDropPercent(1, powerFactor, Reactivity.Capacitive), 1e-6);
        Assert.True(transformer.VoltageDropPercent(1, powerFactor - 0.01, Reactivity.Capacitive) < 0);
    }

    [Theory]
    [InlineData(Reactivity.Inductive)]
    [InlineData(Reactivity.Capacitive)]
    public void WithoutLoadThereIsNoDrop(Reactivity reactivity)
    {
        Assert.Equal(0, DistributionTransformer().VoltageDropPercent(0, 0.5, reactivity), 1e-12);
    }

    // Transformer: limits of the load

    [Fact]
    public void AQuadratureDropOfOneOrMoreIsRejected()
    {
        // u_k = 50 %, P_k = 0, cos φ = 1: b = β·0.5. β = 1.9 gives b = 0.95 and U₂ = √(1 − 0.9025) = 31.225 %, a drop of 68.775 %.
        // β = 2 gives b = 1, and no real voltage solves the equation.
        var transformer = new Transformer(PhaseSystem.ThreePhase, 100e3, 10e3, 400, 50, 0, 0);

        Assert.Equal(68.7750, transformer.VoltageDropPercent(1.9, 1, Reactivity.Inductive), 1e-4);
        Assert.Throws<ArgumentOutOfRangeException>(() => transformer.VoltageDropPercent(2, 1, Reactivity.Inductive));
    }

    [Fact]
    public void AnInPhaseDropBeyondTheSupplyVoltageIsRejected()
    {
        // u_k = 50 %, P_k = 0, cos φ = 0.001 inductive: a ≈ β·0.5 and b ≈ 0. β = 2.5 gives a = 1.25, so U₂ would be negative.
        var transformer = new Transformer(PhaseSystem.ThreePhase, 100e3, 10e3, 400, 50, 0, 0);

        Assert.Throws<ArgumentOutOfRangeException>(() => transformer.VoltageDropPercent(2.5, 0.001, Reactivity.Inductive));
    }

    [Theory]
    [InlineData(-0.1, 0.8)]
    [InlineData(double.NaN, 0.8)]
    [InlineData(1, 0)]
    [InlineData(1, 1.1)]
    public void TheVoltageDropRejectsInvalidLoadFactorOrCosPhi(double loadFactor, double powerFactor)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => DistributionTransformer().VoltageDropPercent(loadFactor, powerFactor, Reactivity.Inductive));
    }

    // Transformer: efficiency and losses

    [Fact]
    public void AWorsePowerFactorLowersTheEfficiency()
    {
        // At β = 1 the losses stay 7.8 kW, but P₂ falls from 630 kW to 504 kW: η = 504 / 511.8 = 98.476 %.
        var transformer = DistributionTransformer();

        Assert.Equal(504e3 / 511.8e3, transformer.Efficiency(1, 0.8), 1e-12);
        Assert.True(transformer.Efficiency(1, 0.8) < transformer.Efficiency(1, 1));
    }

    [Theory]
    [InlineData(0, 0.9)]
    [InlineData(-1, 0.9)]
    [InlineData(1, 0)]
    public void TheEfficiencyRejectsNoLoadAndInvalidCosPhi(double loadFactor, double powerFactor)
    {
        // At β = 0 the efficiency is 0/P₀, which is not a useful number, so the core refuses it.
        Assert.Throws<ArgumentOutOfRangeException>(() => DistributionTransformer().Efficiency(loadFactor, powerFactor));
    }

    [Fact]
    public void WithoutLoadLossTheEfficiencyRisesWithoutLimit()
    {
        // P_k = 0 gives u_r = 0, u_x = u_k and no finite β of maximum efficiency.
        var transformer = new Transformer(PhaseSystem.ThreePhase, 630e3, 20e3, 400, 6, 0, 1300);

        Assert.Equal(0, transformer.ResistivePercent);
        Assert.Equal(6, transformer.ReactivePercent, 1e-12);
        Assert.Equal(double.PositiveInfinity, transformer.LoadFactorOfMaximumEfficiency);
    }

    [Fact]
    public void WithoutNoLoadLossTheEfficiencyIsHighestAtNoLoad()
    {
        // P₀ = 0: β = √(0/P_k) = 0. Then η = 1/(1 + β·P_k/(S_r·cos φ)) falls from 100 % as soon as load flows.
        var transformer = new Transformer(PhaseSystem.ThreePhase, 630e3, 20e3, 400, 6, 6500, 0);

        Assert.Equal(0, transformer.LoadFactorOfMaximumEfficiency);
        Assert.Equal(1 / (1 + 1e-6 * 6500 / 630e3), transformer.Efficiency(1e-6, 1), 1e-12);
        Assert.Equal(0, transformer.TotalLossWatt(0));
    }

    [Fact]
    public void AtNoLoadOnlyTheNoLoadLossRemains()
    {
        Assert.Equal(1300, DistributionTransformer().TotalLossWatt(0));
        Assert.Equal(1300 + 4 * 6500, DistributionTransformer().TotalLossWatt(2), 1e-9);
    }

    // Transformer: boundaries of the rated data

    [Fact]
    public void AResistiveShortCircuitImpedanceIsTheBoundary()
    {
        // P_k/S_r = 64 W / 1024 VA = 6.25 % = u_k, so u_x = 0 and φ_k = 0. At cos φ = 1 the drop is β·u_k = 6.25 %.
        var transformer = new Transformer(PhaseSystem.SinglePhase, 1024, 230, 23, 6.25, 64, 0);

        Assert.Equal(0, transformer.ReactivePercent);
        Assert.Equal(6.25, transformer.VoltageDropPercent(1, 1, Reactivity.Inductive), 1e-12);
    }

    [Fact]
    public void ALoadLossAboveTheShortCircuitVoltageIsRejected()
    {
        // 64.001 W / 1024 VA = 6.2501 % is more than u_k = 6.25 %, so X_k would be imaginary.
        Assert.Throws<ArgumentException>(() => new Transformer(PhaseSystem.SinglePhase, 1024, 230, 23, 6.25, 64.001, 0));
    }

    [Theory]
    [InlineData(0, 230, 23, 4, 100, 10)]
    [InlineData(10e3, 0, 23, 4, 100, 10)]
    [InlineData(10e3, 230, 0, 4, 100, 10)]
    [InlineData(10e3, 230, 23, 0, 100, 10)]
    [InlineData(10e3, 230, 23, 100, 100, 10)]
    [InlineData(10e3, 230, 23, -4, 100, 10)]
    [InlineData(10e3, 230, 23, 4, -1, 10)]
    [InlineData(10e3, 230, 23, 4, 100, -1)]
    [InlineData(double.NaN, 230, 23, 4, 100, 10)]
    public void TheTransformerRejectsRatedDataOutsideTheirRange(
        double ratedVoltAmpere, double primaryVolt, double secondaryVolt, double shortCircuitPercent, double loadLossWatt, double noLoadLossWatt)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new Transformer(
            PhaseSystem.ThreePhase, ratedVoltAmpere, primaryVolt, secondaryVolt, shortCircuitPercent, loadLossWatt, noLoadLossWatt));
    }

    [Fact]
    public void AShortCircuitVoltageJustBelow100PercentIsAccepted()
    {
        // u_k = 99.9 %: I_k = I_r / 0.999 = 1.001·I_r.
        var transformer = new Transformer(PhaseSystem.SinglePhase, 10e3, 230, 23, 99.9, 0, 0);

        Assert.Equal(100 / 99.9, transformer.ShortCircuitCurrent(1), 1e-12);
    }

    [Fact]
    public void TheReferredImpedanceRejectsAZeroLoad()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => DistributionTransformer().PrimaryOhm(0));
    }

    [Fact]
    public void AStepUpTransformerMakesTheLoadLookSmallerOnThePrimarySide()
    {
        // ü = 400 V / 20 kV = 0.02, so 2500 Ω on the 20 kV side appears as 0.02² · 2500 Ω = 1 Ω on the 400 V side.
        var transformer = new Transformer(PhaseSystem.ThreePhase, 630e3, 400, 20e3, 6, 6500, 1300);

        Assert.Equal(1, transformer.PrimaryOhm(2500), 1e-12);
    }

    [Theory]
    [InlineData(1000e6, 400e3, 21e3, 15)]
    [InlineData(1, 230, 12, 20)]
    public void VeryLargeAndVerySmallTransformersKeepTheirRelativePrecision(double ratedVoltAmpere, double primaryVolt, double secondaryVolt, double shortCircuitPercent)
    {
        // 1000 MVA, 400 kV / 21 kV: I_2r = 1e9 / (√3·21e3) = 27.49 kA. 1 VA, 230 V / 12 V: I_2r = 1 / (√3·12) = 48.11 mA.
        var transformer = new Transformer(PhaseSystem.ThreePhase, ratedVoltAmpere, primaryVolt, secondaryVolt, shortCircuitPercent, 0, 0);
        double rated = ratedVoltAmpere / (Math.Sqrt(3) * secondaryVolt);
        double impedance = shortCircuitPercent / 100 * secondaryVolt * secondaryVolt / ratedVoltAmpere;

        Assert.Equal(rated, transformer.SecondaryRatedAmpere, rated * 1e-12);
        Assert.Equal(rated * 100 / shortCircuitPercent, transformer.ShortCircuitCurrent(rated), rated * 1e-10);
        Assert.Equal(impedance, transformer.ReferredOhm(shortCircuitPercent, secondaryVolt), impedance * 1e-12);
    }

    // Balanced load: given as active power and cos φ

    [Theory]
    [InlineData(ThreePhaseConnection.Star, Reactivity.Inductive, 8, 6)]
    [InlineData(ThreePhaseConnection.Star, Reactivity.Capacitive, 8, -6)]
    [InlineData(ThreePhaseConnection.Delta, Reactivity.Inductive, 24, 18)]
    [InlineData(ThreePhaseConnection.Delta, Reactivity.Capacitive, 24, -18)]
    public void AnActivePowerGivesTheImpedanceForEachConnectionAndLoadType(
        ThreePhaseConnection connection, Reactivity reactivity, double real, double imaginary)
    {
        // 12.8 kW on 400 V with cos φ = 0.8: I = 12800 W / (√3 · 400 V · 0.8) = 23.094 A.
        // Star |Z| = 230.94 V / 23.094 A = 10 Ω, delta |Z| = 30 Ω, at ±36.87°.
        Complex impedance = BalancedLoad.ImpedanceFromPower(400, 12.8e3, 0.8, reactivity, connection);

        Assert.Equal(real, impedance.Real, 1e-9);
        Assert.Equal(imaginary, impedance.Imaginary, 1e-9);
    }

    [Theory]
    [InlineData(ThreePhaseConnection.Star)]
    [InlineData(ThreePhaseConnection.Delta)]
    public void TheImpedanceFromAPowerTakesThatPowerAgain(ThreePhaseConnection connection)
    {
        Complex impedance = BalancedLoad.ImpedanceFromPower(690, 55e3, 0.86, Reactivity.Inductive, connection);
        var load = new BalancedLoad(690, impedance, connection);

        Assert.Equal(55e3, load.Power.ActiveWatt, 55e3 * 1e-12);
        Assert.Equal(0.86, load.Power.PowerFactor, 1e-12);
    }

    [Theory]
    [InlineData(12.8e3, 0)]
    [InlineData(0, 0.8)]
    [InlineData(-12.8e3, 0.8)]
    [InlineData(12.8e3, 1.1)]
    public void AnActivePowerNeedsAPositivePowerAndCosPhi(double activeWatt, double powerFactor)
    {
        // P = √3·U·I·cos φ: with cos φ = 0 no current can carry a given P.
        Assert.Throws<ArgumentOutOfRangeException>(
            () => BalancedLoad.ImpedanceFromPower(400, activeWatt, powerFactor, Reactivity.Inductive, ThreePhaseConnection.Star));
    }

    [Theory]
    [InlineData(Reactivity.Inductive, 10)]
    [InlineData(Reactivity.Capacitive, -10)]
    public void AMeasurementWithCosPhiZeroGivesAPureReactance(Reactivity reactivity, double reactance)
    {
        // 400 V, I = 230.94 V / 10 Ω = 23.094 A, cos φ = 0: Z = ±j10 Ω with a real part of exactly 0, so P = 0.
        Complex impedance = BalancedLoad.ImpedanceFromMeasurement(400, PhaseVolt / 10, 0, reactivity, ThreePhaseConnection.Star);
        var load = new BalancedLoad(400, impedance, ThreePhaseConnection.Star);

        Assert.Equal(0, impedance.Real);
        Assert.Equal(reactance, impedance.Imaginary, 1e-9);
        Assert.Equal(0, load.Power.ActiveWatt);
        Assert.Equal(Math.Sign(reactance) * 16000, load.Power.ReactiveVar, 1e-6);
    }

    // Unbalanced load: neutral impedance

    [Fact]
    public void ANeutralImpedanceShiftsTheStarPointByItsShareOfTheVoltage()
    {
        // Z₁ = 9 Ω, L2 and L3 open, Z_N = 1 Ω: Z₁ and Z_N in series across U_1N.
        // I₁ = I_N = 230.94 V / 10 Ω = 23.094 A, U_N'N = I_N · Z_N = 23.094 V, Z₁ gets 207.85 V.
        // Millman: U_N'N = U_1N · (1/9) / (1/9 + 1) = U_1N / 10. P₁ = 23.094² · 9 = 4800 W, P_N = 23.094² · 1 = 533.33 W.
        var load = new UnbalancedLoad(400, [new Complex(9, 0), null, null], UnbalancedConnection.StarWithNeutral, new Complex(1, 0));

        Assert.Equal(PhaseVolt / 10, load.LineCurrents[0].Magnitude, 1e-9);
        Assert.Equal(PhaseVolt / 10, load.NeutralCurrent.Magnitude, 1e-9);
        AssertPhasor(new Complex(PhaseVolt / 10, 0), load.StarPointShift, 1e-9);
        Assert.Equal(0.9 * PhaseVolt, load.LoadVoltages[0].Magnitude, 1e-9);
        Assert.Equal(4800, load.TotalPower.Real, 1e-6);
        Assert.Equal(1600.0 / 3, load.NeutralPower.Real, 1e-6);
    }

    [Fact]
    public void ANeutralImpedanceOfZeroIsTheIdealNeutral()
    {
        var ideal = new UnbalancedLoad(400, [new Complex(10, 0), new Complex(20, 0), null], UnbalancedConnection.StarWithNeutral);
        var zero = new UnbalancedLoad(400, [new Complex(10, 0), new Complex(20, 0), null], UnbalancedConnection.StarWithNeutral, Complex.Zero);

        Assert.Null(zero.NeutralImpedance);
        Assert.Equal(Complex.Zero, zero.StarPointShift);
        Assert.Equal(Complex.Zero, zero.NeutralPower);
        AssertPhasor(ideal.NeutralCurrent, zero.NeutralCurrent, 1e-12);
    }

    [Fact]
    public void AVeryLargeNeutralImpedanceActsLikeNoNeutral()
    {
        // Z_N = 1 TΩ leaves Y_N = 1e-12 S next to ΣY = 0.15 S. So the result is the one without neutral:
        // Z₁ = 10 Ω and Z₂ = 20 Ω in series across 400 V carry 13.333 A.
        var load = new UnbalancedLoad(400, [new Complex(10, 0), new Complex(20, 0), null], UnbalancedConnection.StarWithNeutral, new Complex(1e12, 0));
        var withoutNeutral = new UnbalancedLoad(400, [new Complex(10, 0), new Complex(20, 0), null], UnbalancedConnection.StarWithoutNeutral);

        Assert.Equal(40.0 / 3, load.LineCurrents[0].Magnitude, 1e-6);
        AssertPhasor(withoutNeutral.StarPointShift, load.StarPointShift, 1e-6);
        Assert.True(load.NeutralCurrent.Magnitude < 1e-9);
    }

    [Fact]
    public void EqualLoadsDrawNoCurrentThroughANeutralImpedance()
    {
        var load = new UnbalancedLoad(400, [new Complex(8, 6), new Complex(8, 6), new Complex(8, 6)], UnbalancedConnection.StarWithNeutral, new Complex(0.5, 0.2));

        AssertPhasor(Complex.Zero, load.NeutralCurrent, 1e-9);
        AssertPhasor(Complex.Zero, load.StarPointShift, 1e-9);
        Assert.Equal(PhaseVolt / 10, load.LineCurrents[1].Magnitude, 1e-9);
    }

    [Fact]
    public void TheNeutralCurrentIsTheStarPointShiftTimesTheNeutralAdmittance()
    {
        // Kirchhoff at N': I₁ + I₂ + I₃ = U_N'N / Z_N.
        Complex neutral = new(0.4, 0.3);
        var load = new UnbalancedLoad(400, [new Complex(10, 0), new Complex(20, 10), new Complex(5, -5)], UnbalancedConnection.StarWithNeutral, neutral);

        AssertPhasor(load.StarPointShift / neutral, load.NeutralCurrent, 1e-9);
    }

    [Fact]
    public void AnInductiveLoadOnACapacitiveNeutralIsRejectedAsResonance()
    {
        // Y₁ = 1/(j10 Ω) = −j0.1 S and Y_N = 1/(−j10 Ω) = +j0.1 S add up to zero.
        Assert.Throws<ArgumentException>(
            () => new UnbalancedLoad(400, [new Complex(0, 10), null, null], UnbalancedConnection.StarWithNeutral, new Complex(0, -10)));
    }

    [Theory]
    [InlineData(-1, 0)]
    [InlineData(double.NaN, 0)]
    [InlineData(1, double.PositiveInfinity)]
    public void ANeutralImpedanceThatIsActiveOrNotFiniteIsRejected(double real, double imaginary)
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => new UnbalancedLoad(400, [new Complex(10, 0), null, null], UnbalancedConnection.StarWithNeutral, new Complex(real, imaginary)));
    }

    [Theory]
    [InlineData(UnbalancedConnection.StarWithoutNeutral)]
    [InlineData(UnbalancedConnection.Delta)]
    public void ANeutralImpedanceNeedsTheStarWithNeutral(UnbalancedConnection connection)
    {
        Assert.Throws<ArgumentException>(() => new UnbalancedLoad(400, [new Complex(10, 0), null, null], connection, new Complex(1, 0)));
    }

    // Transformer: voltage factor and supply

    [Fact]
    public void AStiffSupplyWithCOneGivesTheRatedCurrentOverUk()
    {
        var transformer = DistributionTransformer();

        Assert.Equal(transformer.ShortCircuitCurrent(transformer.SecondaryRatedAmpere), transformer.ShortCircuitAmpere(400, 1, null), 1e-6);
        Assert.Equal(transformer.ShortCircuitCurrent(transformer.PrimaryRatedAmpere), transformer.ShortCircuitAmpere(20e3, 1, null), 1e-9);
    }

    [Theory]
    [InlineData(1.00, 15155.4446)]
    [InlineData(1.05, 15913.2168)]
    [InlineData(1.10, 16670.9890)]
    public void TheVoltageFactorRaisesTheCurrentOfAStiffSupplyInProportion(double voltageFactor, double expectedAmpere)
    {
        // I_k = c · I_2r / u_k = c · 909.327 A / 0.06 = c · 15155.44 A.
        Assert.Equal(expectedAmpere, DistributionTransformer().ShortCircuitAmpere(400, voltageFactor, null), 1e-3);
    }

    [Fact]
    public void TheSupplyImpedanceFollowsIec60909WhenRqIsNotKnown()
    {
        // IEC 60909-0: Z_Q = c·U²/S_kQ, and without better data X_Q = 0.995·Z_Q and R_Q = 0.1·X_Q.
        // 400 V, c = 1, 500 MVA: Z_Q = 0.32 mΩ, X_Q = 0.3184 mΩ, R_Q = 0.03184 mΩ.
        Complex supply = Transformer.SupplyImpedance(400, 1, 500e6);

        Assert.Equal(0.3184e-3, supply.Imaginary, 1e-12);
        Assert.Equal(0.03184e-3, supply.Real, 1e-13);
    }

    [Fact]
    public void ASupplyImpedanceLowersTheShortCircuitCurrent()
    {
        // 630 kVA, 20 kV / 400 V, 6 %, 6.5 kW behind 500 MVA with c = 1, worked by hand on the 400 V side:
        // Z_k = 2.62031 + j15.01111 mΩ, Z_Q = 0.03184 + j0.3184 mΩ, |Z_Q + Z_k| = |2.65215 + j15.32951| mΩ = 15.55725 mΩ.
        // I_k = 400 V / (√3 · 15.55725 mΩ) = 14844.5 A instead of 15155.4 A. On the 20 kV side it is 14844.5 A / 50 = 296.89 A.
        var transformer = DistributionTransformer();

        Assert.Equal(14844.54, transformer.ShortCircuitAmpere(400, 1, 500e6), 0.01);
        Assert.Equal(296.8907, transformer.ShortCircuitAmpere(20e3, 1, 500e6), 1e-4);
    }

    [Fact]
    public void TheVoltageFactorAlsoScalesTheSupplyImpedance()
    {
        // c = 1.10 with 500 MVA: X_Q = 0.995 · 1.1 · (400 V)² / 500 MVA = 0.35024 mΩ, R_Q = 0.035024 mΩ.
        // |Z| = |2.65533 + j15.36135| mΩ = 15.58916 mΩ, I_k = 1.1 · 400 V / (√3 · 15.58916 mΩ) = 16295.56 A.
        Assert.Equal(16295.56, DistributionTransformer().ShortCircuitAmpere(400, 1.1, 500e6), 0.01);
    }

    [Fact]
    public void ASinglePhaseTransformerUsesNoRootThree()
    {
        // 10 kVA, 230 V / 23 V, u_k = 4 %, P_k = 200 W behind 1 MVA with c = 1.1, worked by hand on the 23 V side:
        // R_k = 0.02 · 23²/10e3 = 1.058 mΩ, X_k = √12 % · 23²/10e3 = 1.83251 mΩ.
        // X_Q = 0.995 · 1.1 · 23²/1e6 = 0.578991 mΩ, R_Q = 0.0578991 mΩ, |Z| = |1.115899 + j2.411501| mΩ = 2.65717 mΩ.
        // I_k = 1.1 · 23 V / 2.65717 mΩ = 9521.40 A.
        var transformer = new Transformer(PhaseSystem.SinglePhase, 10e3, 230, 23, 4, 200, 50);

        Assert.Equal(9521.40, transformer.ShortCircuitAmpere(23, 1.1, 1e6), 0.01);
    }

    [Fact]
    public void AVeryStrongSupplyActsLikeAStiffSupply()
    {
        var transformer = DistributionTransformer();

        Assert.Equal(transformer.ShortCircuitAmpere(400, 1.05, null), transformer.ShortCircuitAmpere(400, 1.05, 1e300), 1e-6);
    }

    [Theory]
    [InlineData(0, 500e6)]
    [InlineData(-1, 500e6)]
    [InlineData(double.NaN, 500e6)]
    [InlineData(1, 0)]
    [InlineData(1, -500e6)]
    public void TheShortCircuitCurrentRejectsAnInvalidVoltageFactorOrSupplyPower(double voltageFactor, double supplyVoltAmpere)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => DistributionTransformer().ShortCircuitAmpere(400, voltageFactor, supplyVoltAmpere));
    }

    // Transformer: load given as S₂ or I₂

    [Fact]
    public void AnApparentPowerOrACurrentGivesTheLoadFactor()
    {
        // β = S₂/S_r = 472.5 kVA / 630 kVA = 0.75 and β = I₂/I_2r = 681.995 A / 909.327 A = 0.75.
        var transformer = DistributionTransformer();

        Assert.Equal(0.75, transformer.LoadFactorFromPower(472.5e3), 1e-12);
        Assert.Equal(0.75, transformer.LoadFactorFromCurrent(0.75 * transformer.SecondaryRatedAmpere), 1e-12);
        Assert.Equal(0, transformer.LoadFactorFromPower(0));
        Assert.Equal(0, transformer.LoadFactorFromCurrent(0));
    }

    [Fact]
    public void ANegativeLoadIsRejectedInEveryForm()
    {
        var transformer = DistributionTransformer();

        Assert.Throws<ArgumentOutOfRangeException>(() => transformer.LoadFactorFromPower(-1));
        Assert.Throws<ArgumentOutOfRangeException>(() => transformer.LoadFactorFromCurrent(-1));
        Assert.Throws<ArgumentOutOfRangeException>(() => transformer.TotalLossWatt(-1));
    }
}

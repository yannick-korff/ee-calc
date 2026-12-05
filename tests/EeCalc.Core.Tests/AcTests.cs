using System.Numerics;
using EeCalc.Core;

namespace EeCalc.Core.Tests;

public class AcTests
{
    [Fact]
    public void AFirstOrderLowPassIsThreeDecibelDownAtItsCorner()
    {
        Assert.Equal(-3.0103, FirstOrderFilter.GainDb(FilterType.LowPass, 1000, 1000), 1e-4);
        Assert.Equal(-45, FirstOrderFilter.PhaseDegree(FilterType.LowPass, 1000, 1000), 1e-9);
        Assert.Equal(45, FirstOrderFilter.PhaseDegree(FilterType.HighPass, 1000, 1000), 1e-9);
    }

    [Fact]
    public void ADecadeAboveTheCornerTheLowPassIsTwentyDecibelDown()
    {
        // |H| = 1/√101 = −20.04 dB, φ = −arctan 10 = −84.29°.
        Assert.Equal(-20.0432, FirstOrderFilter.GainDb(FilterType.LowPass, 10e3, 1e3), 1e-4);
        Assert.Equal(-84.2894, FirstOrderFilter.PhaseDegree(FilterType.LowPass, 10e3, 1e3), 1e-4);
        Assert.Equal(-20.0432, FirstOrderFilter.GainDb(FilterType.HighPass, 100, 1e3), 1e-4);
    }

    [Fact]
    public void TheCornerOfRcAndRlFollowsFromTheTimeConstant()
    {
        Assert.Equal(159.155, FirstOrderFilter.CornerFromRc(1e3, 1e-6), 1e-3);
        Assert.Equal(15915.5, FirstOrderFilter.CornerFromRl(1e3, 10e-3), 0.1);
        Assert.Equal(1e-6, FirstOrderFilter.CapacitanceForCorner(159.1549431, 1e3), 1e-15);
        Assert.Equal(10e-3, FirstOrderFilter.InductanceForCorner(15915.49431, 1e3), 1e-10);
    }

    [Fact]
    public void ThreeOhmAndFourOhmReactanceGiveTheThreeFourFiveTriangle()
    {
        // X_L = 4 Ω at 50 Hz: L = 4 / (2π·50) = 12.732 mH.
        var network = new AcNetwork(NetworkTopology.Series, 3, 4 / (2 * Math.PI * 50), null);
        Complex impedance = network.ImpedanceAt(50);

        Assert.Equal(5, impedance.Magnitude, 1e-12);
        Assert.Equal(53.1301, Phasor.AngleDegree(impedance), 1e-4);
    }

    [Fact]
    public void TheParallelEquivalentOfThreePlusJFourIsKnown()
    {
        // Y = 1/(3 + j4) = (3 − j4)/25: R_p = 25/3 = 8.333 Ω and X_p = 25/4 = 6.25 Ω.
        EquivalentCircuit parallel = EquivalentCircuit.Parallel(new Complex(3, 4), 50);

        Assert.Equal(25.0 / 3, parallel.ResistanceOhm, 1e-12);
        Assert.Equal(6.25 / (2 * Math.PI * 50), parallel.InductanceHenry!.Value, 1e-12);
    }

    [Fact]
    public void APartWithZeroOhmShortsAParallelNetwork()
    {
        Assert.Equal(Complex.Zero, new AcNetwork(NetworkTopology.Parallel, 0, 1e-3, 1e-6).ImpedanceAt(50));
    }

    /// <summary>
    /// The frequency is greater than zero, so X_C = −1/(ωC) is finite and a capacitor alone is never an open circuit.
    /// </summary>
    [Fact]
    public void ACapacitorAloneInSeriesIsNotAnOpenCircuit()
    {
        Assert.False(Phasor.IsOpen(new AcNetwork(NetworkTopology.Series, null, null, 1e-6).ImpedanceAt(50)));
    }

    [Fact]
    public void TheCompensationFactorMatchesTheManufacturerTables()
    {
        // Capacitor tables (for example of Schneider Electric or ABB) give the factor 0.691 for cos φ 0.70 → 0.95:
        // Q_C = P·(tan φ₁ − tan φ₂).
        PowerTriangle load = PowerTriangle.FromActivePower(100e3, 0.70, Reactivity.Inductive);
        double compensation = AcPower.CompensationVar(load, 0.95, Reactivity.Inductive);

        Assert.Equal(69.15e3, compensation, 20.0);
    }

    [Fact]
    public void ACapacitorBankInStarNeedsThreeTimesTheCapacitanceOfDelta()
    {
        // 100 kvar at 400 V, 50 Hz in delta: C = 100 kvar / (3·ω·U²) = 663.1 µF per capacitor.
        double delta = AcPower.CompensationCapacitanceFarad(PhaseSystem.ThreePhase, ThreePhaseConnection.Delta, 100e3, 400, 50);
        double star = AcPower.CompensationCapacitanceFarad(PhaseSystem.ThreePhase, ThreePhaseConnection.Star, 100e3, 400, 50);

        Assert.Equal(663.15e-6, delta, 0.05e-6);
        Assert.Equal(3 * delta, star, 1e-12);
    }

    [Fact]
    public void ThePowerTriangleHoldsForApparentPower()
    {
        PowerTriangle power = PowerTriangle.FromApparentPower(10e3, 0.8, Reactivity.Capacitive);

        Assert.Equal(8e3, power.ActiveWatt, 1e-9);
        Assert.Equal(-6e3, power.ReactiveVar, 1e-9);
        Assert.Equal(-36.8699, power.AngleDegree, 1e-4);
    }

    [Fact]
    public void TheCornersOfASeriesCircuitLieGeometricallyAroundResonance()
    {
        // L = 1 mH, C = 1 µF, R = 10 Ω: f₀ = 5.033 kHz, Z₀ = 31.62 Ω, Q = 3.162.
        // Independent of the formula used: f₁·f₂ = f₀², f₂ − f₁ = f₀/Q, and |Z| = √2·R at both corners.
        var resonance = new Resonance(NetworkTopology.Series, 10, 1e-3, 1e-6);

        Assert.Equal(5032.92, resonance.ResonanceHz, 0.01);
        Assert.Equal(Math.Sqrt(1000) / 10, resonance.QualityFactor, 1e-9);
        Assert.Equal(resonance.ResonanceHz * resonance.ResonanceHz, resonance.LowerCornerHz * resonance.UpperCornerHz, 1e-3);
        Assert.Equal(resonance.BandwidthHz, resonance.UpperCornerHz - resonance.LowerCornerHz, 1e-9);
        Assert.Equal(10 * Math.Sqrt(2), resonance.Network.ImpedanceAt(resonance.UpperCornerHz).Magnitude, 1e-9);
        Assert.Equal(10 * Math.Sqrt(2), resonance.Network.ImpedanceAt(resonance.LowerCornerHz).Magnitude, 1e-9);
    }

    // Alexander and Sadiku, Fundamentals of Electric Circuits, chapter on frequency response, series resonance example:
    // R = 2 Ω, L = 1 mH, C = 0.4 µF give ω₀ = 50 krad/s, B = R/L = 2 krad/s, Q = 25 and ω₁ ≈ 49 krad/s, ω₂ ≈ 51 krad/s.
    // Worked by hand without rounding: ω₁,₂ = √((R/2L)² + 1/(LC)) ∓ R/(2L) = √(1e6 + 2.5e9) ∓ 1000 = 49010.0 and 51010.0 rad/s.
    [Fact]
    public void TheTextbookSeriesResonanceExampleIsReproduced()
    {
        var resonance = new Resonance(NetworkTopology.Series, 2, 1e-3, 0.4e-6);
        double toOmega = 2 * Math.PI;
        double root = Math.Sqrt(1e6 + 2.5e9);

        Assert.Equal(50e3, toOmega * resonance.ResonanceHz, 50e3 * 1e-12);
        Assert.Equal(25, resonance.QualityFactor, 1e-12);
        Assert.Equal(2e3, toOmega * resonance.BandwidthHz, 2e3 * 1e-12);
        Assert.Equal(root - 1000, toOmega * resonance.LowerCornerHz, 1e-6);
        Assert.Equal(root + 1000, toOmega * resonance.UpperCornerHz, 1e-6);
        Assert.Equal(49e3, toOmega * resonance.LowerCornerHz, 20.0);
        Assert.Equal(51e3, toOmega * resonance.UpperCornerHz, 20.0);
    }

    // Alexander and Sadiku, Fundamentals of Electric Circuits, chapter on frequency response, parallel resonance example:
    // R = 8 kΩ, L = 0.2 mH, C = 8 µF give ω₀ = 25 krad/s, Q = R/(ω₀L) = 1600, B = ω₀/Q = 15.625 rad/s,
    // ω₁ ≈ 24.992 krad/s and ω₂ ≈ 25.008 krad/s.
    [Fact]
    public void TheTextbookParallelResonanceExampleIsReproduced()
    {
        var resonance = new Resonance(NetworkTopology.Parallel, 8e3, 0.2e-3, 8e-6);
        double toOmega = 2 * Math.PI;

        Assert.Equal(25e3, toOmega * resonance.ResonanceHz, 25e3 * 1e-12);
        Assert.Equal(1600, resonance.QualityFactor, 1600 * 1e-12);
        Assert.Equal(15.625, toOmega * resonance.BandwidthHz, 1e-9);
        Assert.Equal(24992, toOmega * resonance.LowerCornerHz, 0.5);
        Assert.Equal(25008, toOmega * resonance.UpperCornerHz, 0.5);
        Assert.Equal(8e3, resonance.ResonanceImpedanceOhm);
    }

    // Alexander and Sadiku, Fundamentals of Electric Circuits, chapter on AC power analysis, power factor correction example:
    // 4 kW at cos φ = 0.8 lagging on 120 V, 60 Hz, corrected to 0.95, need C = 310.5 µF.
    // Worked by hand without rounding: Q₁ = 3 kvar, Q₂ = 4 kW · tan(arccos 0.95) = 1314.74 var, Q_C = 1685.26 var,
    // C = Q_C / (ω·U²) = 1685.26 / (376.991 · 14400) = 310.44 µF. The book rounds Q_C to 1.686 kvar first.
    [Fact]
    public void TheTextbookPowerFactorCorrectionExampleIsReproduced()
    {
        PowerTriangle load = PowerTriangle.FromActivePower(4e3, 0.8, Reactivity.Inductive);
        double compensation = AcPower.CompensationVar(load, 0.95, Reactivity.Inductive);
        double capacitance = AcPower.CompensationCapacitanceFarad(PhaseSystem.SinglePhase, ThreePhaseConnection.Delta, compensation, 120, 60);

        Assert.Equal(3e3, load.ReactiveVar, 1e-9);
        Assert.Equal(5e3, load.ApparentVoltAmpere, 1e-9);
        Assert.Equal(1685.26, compensation, 0.01);
        Assert.Equal(310.44e-6, capacitance, 0.01e-6);
        Assert.Equal(310.5e-6, capacitance, 0.1e-6);
    }

    // Worked by hand, the README example of the impedance card: 10 Ω, 100 mH and 220 µF in series at 50 Hz.
    // X = 2π·50·0.1 − 1/(2π·50·220e-6) = 31.4159 − 14.4686 = 16.9473 Ω, |Z| = √(10² + 16.9473²) = 19.6777 Ω,
    // φ = arctan(16.9473/10) = 59.45°. On 230 V: I = 11.6884 A, P = I²·R = 1366.2 W, Q = I²·X = 2315.3 var.
    [Fact]
    public void TheReadmeImpedanceExampleIsReproduced()
    {
        Complex impedance = new AcNetwork(NetworkTopology.Series, 10, 0.1, 220e-6).ImpedanceAt(50);
        double current = 230 / impedance.Magnitude;

        Assert.Equal(16.9473, impedance.Imaginary, 1e-4);
        Assert.Equal(19.6777, impedance.Magnitude, 1e-4);
        Assert.Equal(59.45, Phasor.AngleDegree(impedance), 0.01);
        Assert.Equal(11.6884, current, 1e-4);
        Assert.Equal(1366.2, current * current * 10, 0.1);
        Assert.Equal(2315.3, current * current * impedance.Imaginary, 0.1);
    }

    // Worked by hand, the README example of the filter card: 1 kΩ and 100 nF give f_c = 1/(2π·1e-4 s) = 1591.55 Hz.
    // At 10 kHz: f/f_c = 6.28319, |H| = 1/√(1 + 39.4784) = 0.157177 = −16.072 dB, φ = −arctan 6.28319 = −80.957°.
    [Fact]
    public void TheReadmeFilterExampleIsReproduced()
    {
        double corner = FirstOrderFilter.CornerFromRc(1e3, 100e-9);

        Assert.Equal(1591.55, corner, 0.01);
        Assert.Equal(0.157177, FirstOrderFilter.Transfer(FilterType.LowPass, 10e3, corner).Magnitude, 1e-6);
        Assert.Equal(-16.072, FirstOrderFilter.GainDb(FilterType.LowPass, 10e3, corner), 1e-3);
        Assert.Equal(-80.957, FirstOrderFilter.PhaseDegree(FilterType.LowPass, 10e3, corner), 1e-3);
    }

    // Worked by hand, the README example of the power card: 100 kW at cos φ = 0.7 on 400 V three-phase.
    // S₁ = 100/0.7 = 142.857 kVA, I₁ = S₁/(√3·400 V) = 206.20 A. After compensation to 0.95: S₂ = 105.263 kVA,
    // I₂ = 151.93 A, so the current falls by 1 − 0.7/0.95 = 26.3 %.
    [Fact]
    public void TheReadmePowerExampleIsReproduced()
    {
        PowerTriangle load = PowerTriangle.FromActivePower(100e3, 0.7, Reactivity.Inductive);
        double compensation = AcPower.CompensationVar(load, 0.95, Reactivity.Inductive);
        var after = new PowerTriangle(load.ActiveWatt, load.ReactiveVar - compensation);
        double before = AcPower.Current(PhaseSystem.ThreePhase, load.ApparentVoltAmpere, 400);
        double afterCurrent = AcPower.Current(PhaseSystem.ThreePhase, after.ApparentVoltAmpere, 400);

        Assert.Equal(142.857e3, load.ApparentVoltAmpere, 1.0);
        Assert.Equal(206.20, before, 0.01);
        Assert.Equal(105.263e3, after.ApparentVoltAmpere, 1.0);
        Assert.Equal(151.93, afterCurrent, 0.01);
        Assert.Equal(1 - 0.7 / 0.95, 1 - afterCurrent / before, 1e-12);
    }

    // Worked by hand, the README example of the resonance card: 1 mH, 0.1 µF and 10 Ω in series.
    // f₀ = 1/(2π·√1e-10) = 1/(2π·1e-5 s) = 15915.5 Hz, Z₀ = √(1e-3/1e-7) = 100 Ω, Q = 100/10 = 10.
    // The README formula for the lossy coil gives f₀·√(1 − R²C/L) and |Z| = (1 + Q²)·R. With R = 10 Ω in the coil:
    // f₀·√(1 − 0.01) = 15835.7 Hz, Q = ω₀L/R = 9.9499 and (1 + 99)·10 Ω = 1 kΩ = L/(RC).
    [Fact]
    public void TheReadmeResonanceExampleIsReproduced()
    {
        var series = new Resonance(NetworkTopology.Series, 10, 1e-3, 0.1e-6);
        var coil = new Resonance(NetworkTopology.CoilParallelCapacitor, 10, 1e-3, 0.1e-6);

        Assert.Equal(15915.5, series.ResonanceHz, 0.05);
        Assert.Equal(100, series.CharacteristicOhm, 1e-9);
        Assert.Equal(10, series.QualityFactor, 1e-9);
        Assert.Equal(15915.494 * Math.Sqrt(0.99), coil.ResonanceHz, 0.01);
        Assert.Equal(Math.Sqrt(99), coil.QualityFactor, 1e-9);
        Assert.Equal(1000, coil.ResonanceImpedanceOhm, 1e-9);
    }

    [Fact]
    public void ACoilParallelToACapacitorIsRealAtItsResonance()
    {
        var resonance = new Resonance(NetworkTopology.CoilParallelCapacitor, 5, 1e-3, 1e-6);
        Complex impedance = resonance.Network.ImpedanceAt(resonance.ResonanceHz);

        Assert.Equal(0, impedance.Imaginary, 1e-9);
        Assert.Equal(1e-3 / (5 * 1e-6), impedance.Real, 1e-9);
    }
}

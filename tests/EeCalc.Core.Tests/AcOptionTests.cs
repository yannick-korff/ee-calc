using System.Numerics;
using EeCalc.Core;

namespace EeCalc.Core.Tests;

/// <summary>
/// Every select option of the AC cards at the core level: the circuit (series, parallel, coil parallel to C),
/// the phase system, the load type, the connection of the capacitor bank, the filter type and parts and the filter load R_L. The edge cases cover
/// missing and zero parts, resonance, critical damping, the switch points of the formulas and the invalid inputs.
/// Most tests use ω = 1000 1/s, so 10 mH and 100 µF both give 10 Ω and the numbers stay round.
/// </summary>
public class AcOptionTests
{
    /// <summary>
    /// f = 1000 / (2π) Hz gives ω = 1000 1/s.
    /// </summary>
    private const double OmegaThousandHz = 1000 / (2 * Math.PI);

    private static void AssertRelative(double expected, double actual, double tolerance = 1e-9)
    {
        Assert.True(Math.Abs(actual / expected - 1) <= tolerance, $"Expected {expected}, got {actual}.");
    }

    private static void AssertComplex(Complex expected, Complex actual, double tolerance = 1e-9)
    {
        Assert.Equal(expected.Real, actual.Real, tolerance);
        Assert.Equal(expected.Imaginary, actual.Imaginary, tolerance);
    }

    // AcNetwork: series

    /// <summary>
    /// X_L = ωL = 1000 · 20 mH = 20 Ω and X_C = −1/(ωC) = −1/(1000 · 100 µF) = −10 Ω, so Z = 10 + j10 Ω.
    /// </summary>
    [Fact]
    public void ASeriesCircuitAddsTheSignedReactances()
    {
        var network = new AcNetwork(NetworkTopology.Series, 10, 20e-3, 100e-6);

        AssertComplex(new Complex(10, 10), network.ImpedanceAt(OmegaThousandHz));
    }

    /// <summary>
    /// X_L = 10 Ω and X_C = −10 Ω cancel, so only R = 10 Ω is left.
    /// </summary>
    [Fact]
    public void ASeriesCircuitIsRealAtResonance()
    {
        var network = new AcNetwork(NetworkTopology.Series, 10, 10e-3, 100e-6);

        AssertComplex(new Complex(10, 0), network.ImpedanceAt(OmegaThousandHz));
    }

    [Fact]
    public void AMissingCapacitorInSeriesActsAsAShortCircuit()
    {
        var network = new AcNetwork(NetworkTopology.Series, 10, 10e-3, null);

        AssertComplex(new Complex(10, 10), network.ImpedanceAt(OmegaThousandHz));
    }

    [Fact]
    public void ACapacitorAloneHasANegativeReactance()
    {
        var network = new AcNetwork(NetworkTopology.Series, null, null, 100e-6);

        AssertComplex(new Complex(0, -10), network.ImpedanceAt(OmegaThousandHz));
    }

    [Fact]
    public void ZeroOhmAndZeroHenryInSeriesLeaveOnlyTheCapacitor()
    {
        var network = new AcNetwork(NetworkTopology.Series, 0, 0, 100e-6);

        AssertComplex(new Complex(0, -10), network.ImpedanceAt(OmegaThousandHz));
    }

    /// <summary>
    /// At 1e-300 Hz the capacitor dominates: X_C = −1/(2π · 1e-300 Hz · 1 µF) = −1.59155e305 Ω, which is still finite.
    /// </summary>
    [Fact]
    public void AtAVeryLowFrequencyTheSeriesCapacitorDominates()
    {
        Complex impedance = new AcNetwork(NetworkTopology.Series, 10, 1e-3, 1e-6).ImpedanceAt(1e-300);

        Assert.Equal(10, impedance.Real, 1e-9);
        AssertRelative(-1.0 / (2 * Math.PI * 1e-300 * 1e-6), impedance.Imaginary);
    }

    // AcNetwork: parallel

    /// <summary>
    /// Y = 1/R − j/(ωL) + jωC = 0.1 − j0.1 + j0.1 S = 0.1 S, so Z = 10 Ω.
    /// </summary>
    [Fact]
    public void AParallelCircuitIsRealAtResonance()
    {
        var network = new AcNetwork(NetworkTopology.Parallel, 10, 10e-3, 100e-6);

        AssertComplex(new Complex(10, 0), network.ImpedanceAt(OmegaThousandHz));
    }

    /// <summary>
    /// Y = 0.1 − j0.1 S, so Z = (0.1 + j0.1) / 0.02 = 5 + j5 Ω. A missing capacitor is an open circuit here.
    /// </summary>
    [Fact]
    public void AMissingCapacitorInParallelActsAsAnOpenCircuit()
    {
        var network = new AcNetwork(NetworkTopology.Parallel, 10, 10e-3, null);

        AssertComplex(new Complex(5, 5), network.ImpedanceAt(OmegaThousandHz));
    }

    [Fact]
    public void AnInductorWithZeroHenryShortsAParallelCircuit()
    {
        Assert.Equal(Complex.Zero, new AcNetwork(NetworkTopology.Parallel, 10, 0, 100e-6).ImpedanceAt(50));
    }

    /// <summary>
    /// f = 1/(2π) Hz gives exactly ω = 1 1/s in floating point. With L = 1 H and C = 1 F the admittances
    /// −j/(ωL) and jωC cancel to zero, and the open circuit is returned as an infinite impedance.
    /// </summary>
    [Fact]
    public void ALosslessParallelCircuitIsOpenAtExactResonance()
    {
        Complex impedance = new AcNetwork(NetworkTopology.Parallel, null, 1, 1).ImpedanceAt(1 / (2 * Math.PI));

        Assert.True(Phasor.IsOpen(impedance));
    }

    [Fact]
    public void AResistorAloneInParallelIsTheResistor()
    {
        AssertComplex(new Complex(47, 0), new AcNetwork(NetworkTopology.Parallel, 47, null, null).ImpedanceAt(50));
    }

    // AcNetwork: coil parallel to capacitor

    /// <summary>
    /// Coil 10 + j10 Ω parallel to −j10 Ω: (10 + j10)·(−j10) / (10 + j10 − j10) = (100 − j100) / 10 = 10 − j10 Ω.
    /// </summary>
    [Fact]
    public void ACoilParallelToACapacitorCombinesBothBranches()
    {
        var network = new AcNetwork(NetworkTopology.CoilParallelCapacitor, 10, 10e-3, 100e-6);

        AssertComplex(new Complex(10, -10), network.ImpedanceAt(OmegaThousandHz));
    }

    [Fact]
    public void ACoilWithoutCapacitorIsTheCoilAlone()
    {
        var network = new AcNetwork(NetworkTopology.CoilParallelCapacitor, 10, 10e-3, null);

        AssertComplex(new Complex(10, 10), network.ImpedanceAt(OmegaThousandHz));
    }

    /// <summary>
    /// j20 Ω parallel to −j10 Ω: (j20 · −j10) / (j10) = 200 / j10 = −j20 Ω. Above resonance the capacitor wins.
    /// </summary>
    [Fact]
    public void ALosslessCoilParallelToACapacitorIsCapacitiveAboveResonance()
    {
        var network = new AcNetwork(NetworkTopology.CoilParallelCapacitor, null, 20e-3, 100e-6);

        AssertComplex(new Complex(0, -20), network.ImpedanceAt(OmegaThousandHz));
    }

    /// <summary>
    /// f = 1/(2π) Hz gives exactly ω = 1 1/s. A coil of 1 H without R and 1 F have j1 Ω ∥ −j1 Ω, which cancel to an
    /// open circuit. The same holds with R = 0 Ω in the coil branch.
    /// </summary>
    [Theory]
    [InlineData(null)]
    [InlineData(0.0)]
    public void ALosslessCoilParallelToACapacitorIsOpenAtExactResonance(double? resistanceOhm)
    {
        Complex impedance = new AcNetwork(NetworkTopology.CoilParallelCapacitor, resistanceOhm, 1, 1).ImpedanceAt(1 / (2 * Math.PI));

        Assert.True(Phasor.IsOpen(impedance));
    }

    [Fact]
    public void ACoilWithZeroOhmAndZeroHenryShortsTheCapacitor()
    {
        Assert.Equal(Complex.Zero, new AcNetwork(NetworkTopology.CoilParallelCapacitor, 0, 0, 100e-6).ImpedanceAt(50));
    }

    // AcNetwork: invalid input

    [Theory]
    [InlineData(NetworkTopology.Series)]
    [InlineData(NetworkTopology.Parallel)]
    [InlineData(NetworkTopology.CoilParallelCapacitor)]
    public void ANetworkWithoutAnyPartIsRejected(NetworkTopology topology)
    {
        Assert.Throws<ArgumentException>(() => new AcNetwork(topology, null, null, null));
    }

    [Fact]
    public void ANegativePartOrAZeroCapacitanceIsRejected()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new AcNetwork(NetworkTopology.Series, -1, null, null));
        Assert.Throws<ArgumentOutOfRangeException>(() => new AcNetwork(NetworkTopology.Series, null, -1e-3, null));
        Assert.Throws<ArgumentOutOfRangeException>(() => new AcNetwork(NetworkTopology.Series, null, null, 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => new AcNetwork(NetworkTopology.Series, double.NaN, null, null));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-50)]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    public void AFrequencyThatIsNotPositiveAndFiniteIsRejected(double frequency)
    {
        var network = new AcNetwork(NetworkTopology.Series, 10, null, null);

        Assert.Throws<ArgumentOutOfRangeException>(() => network.ImpedanceAt(frequency));
    }

    // EquivalentCircuit

    /// <summary>
    /// 3 + j4 Ω at ω = 1000 1/s: R_s = 3 Ω and L_s = X/ω = 4 mH.
    /// </summary>
    [Fact]
    public void TheSeriesEquivalentOfAnInductiveImpedanceHasAnInductor()
    {
        EquivalentCircuit series = EquivalentCircuit.Series(new Complex(3, 4), OmegaThousandHz);

        Assert.Equal(3, series.ResistanceOhm, 1e-12);
        AssertRelative(4e-3, series.InductanceHenry!.Value);
        Assert.Null(series.CapacitanceFarad);
    }

    /// <summary>
    /// 10 − j10 Ω: C_s = −1/(ωX) = 1/(1000 · 10) = 100 µF. Y = (10 + j10)/200 = 0.05 + j0.05 S,
    /// so R_p = 20 Ω and C_p = B/ω = 50 µF.
    /// </summary>
    [Fact]
    public void BothEquivalentsOfACapacitiveImpedanceHaveACapacitor()
    {
        EquivalentCircuit series = EquivalentCircuit.Series(new Complex(10, -10), OmegaThousandHz);
        EquivalentCircuit parallel = EquivalentCircuit.Parallel(new Complex(10, -10), OmegaThousandHz);

        Assert.Equal(10, series.ResistanceOhm, 1e-12);
        AssertRelative(100e-6, series.CapacitanceFarad!.Value);
        Assert.Null(series.InductanceHenry);
        AssertRelative(20, parallel.ResistanceOhm);
        AssertRelative(50e-6, parallel.CapacitanceFarad!.Value);
        Assert.Null(parallel.InductanceHenry);
    }

    [Fact]
    public void AResistiveImpedanceHasNoReactivePartInEitherEquivalent()
    {
        EquivalentCircuit series = EquivalentCircuit.Series(new Complex(10, 0), 50);
        EquivalentCircuit parallel = EquivalentCircuit.Parallel(new Complex(10, 0), 50);

        Assert.Null(series.InductanceHenry);
        Assert.Null(series.CapacitanceFarad);
        Assert.Null(parallel.InductanceHenry);
        Assert.Null(parallel.CapacitanceFarad);
        Assert.Equal(10, parallel.ResistanceOhm, 1e-12);
    }

    /// <summary>
    /// j10 Ω has Y = −j0.1 S and G = 0, so R_p is infinite and L_p = −1/(ωB) = 1/(1000 · 0.1) = 10 mH.
    /// </summary>
    [Fact]
    public void APurelyReactiveImpedanceHasAnInfiniteParallelResistance()
    {
        EquivalentCircuit parallel = EquivalentCircuit.Parallel(new Complex(0, 10), OmegaThousandHz);

        Assert.True(double.IsPositiveInfinity(parallel.ResistanceOhm));
        AssertRelative(10e-3, parallel.InductanceHenry!.Value);
    }

    // AcPower: phase system

    /// <summary>
    /// Single-phase S = U·I = 230 V · 10 A = 2300 VA. Three-phase S = √3·U·I = √3 · 400 V · 10 A = 6928.20 VA.
    /// </summary>
    [Fact]
    public void ThreePhaseHasTheFactorRootThreeAndSinglePhaseHasNone()
    {
        Assert.Equal(2300, AcPower.ApparentPower(PhaseSystem.SinglePhase, 230, 10), 1e-9);
        Assert.Equal(6928.203, AcPower.ApparentPower(PhaseSystem.ThreePhase, 400, 10), 1e-3);
        Assert.Equal(10, AcPower.Current(PhaseSystem.SinglePhase, 2300, 230), 1e-12);
        Assert.Equal(10, AcPower.Current(PhaseSystem.ThreePhase, 6928.203230275509, 400), 1e-9);
    }

    [Fact]
    public void ZeroApparentPowerGivesZeroCurrent()
    {
        Assert.Equal(0, AcPower.Current(PhaseSystem.ThreePhase, 0, 400));
    }

    [Fact]
    public void InvalidVoltagesAndCurrentsAreRejected()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => AcPower.ApparentPower(PhaseSystem.SinglePhase, 0, 10));
        Assert.Throws<ArgumentOutOfRangeException>(() => AcPower.ApparentPower(PhaseSystem.SinglePhase, 230, -1));
        Assert.Throws<ArgumentOutOfRangeException>(() => AcPower.Current(PhaseSystem.SinglePhase, -1, 230));
        Assert.Throws<ArgumentOutOfRangeException>(() => AcPower.Current(PhaseSystem.SinglePhase, 1000, 0));
    }

    /// <summary>
    /// 1e200 V · 1e200 A overflows to infinity, which is rejected instead of returned.
    /// </summary>
    [Fact]
    public void AnApparentPowerThatOverflowsIsRejected()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => AcPower.ApparentPower(PhaseSystem.ThreePhase, 1e200, 1e200));
    }

    // PowerTriangle: load type

    /// <summary>
    /// P = 8 kW at cos φ = 0.8: tan φ = 0.75, so |Q| = 6 kvar, S = 10 kVA and φ = ±36.87°.
    /// </summary>
    [Theory]
    [InlineData(Reactivity.Inductive, 6e3, 36.8699)]
    [InlineData(Reactivity.Capacitive, -6e3, -36.8699)]
    public void TheLoadTypeSetsTheSignOfQAndOfTheAngle(Reactivity reactivity, double reactiveVar, double angleDegree)
    {
        PowerTriangle power = PowerTriangle.FromActivePower(8e3, 0.8, reactivity);

        Assert.Equal(reactiveVar, power.ReactiveVar, 1e-9);
        Assert.Equal(10e3, power.ApparentVoltAmpere, 1e-9);
        Assert.Equal(0.8, power.PowerFactor, 1e-12);
        Assert.Equal(angleDegree, power.AngleDegree, 1e-4);
    }

    [Theory]
    [InlineData(Reactivity.Inductive)]
    [InlineData(Reactivity.Capacitive)]
    public void APowerFactorOfOneHasNoReactivePower(Reactivity reactivity)
    {
        PowerTriangle fromActive = PowerTriangle.FromActivePower(1e3, 1, reactivity);
        PowerTriangle fromApparent = PowerTriangle.FromApparentPower(1e3, 1, reactivity);

        Assert.Equal(0, fromActive.ReactiveVar, 1e-12);
        Assert.Equal(0, fromApparent.ReactiveVar, 1e-12);
        Assert.Equal(1e3, fromApparent.ActiveWatt, 1e-12);
        Assert.Equal(0, fromActive.AngleDegree, 1e-12);
    }

    /// <summary>
    /// At cos φ = 1e-6, tan φ = √(1 − 1e-12) / 1e-6 ≈ 1e6, so 1 W of active power comes with about 1 Mvar.
    /// </summary>
    [Fact]
    public void AVerySmallPowerFactorGivesAVeryLargeReactivePower()
    {
        PowerTriangle power = PowerTriangle.FromActivePower(1, 1e-6, Reactivity.Inductive);

        AssertRelative(1e6, power.ReactiveVar, 1e-9);
        AssertRelative(1e-6, power.PowerFactor, 1e-9);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-0.5)]
    [InlineData(1.0000001)]
    [InlineData(double.NaN)]
    public void APowerFactorOutsideZeroToOneIsRejected(double powerFactor)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => PowerTriangle.FromActivePower(1e3, powerFactor, Reactivity.Inductive));
        Assert.Throws<ArgumentOutOfRangeException>(() => PowerTriangle.FromApparentPower(1e3, powerFactor, Reactivity.Inductive));
    }

    [Fact]
    public void ZeroActiveOrApparentPowerIsRejected()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => PowerTriangle.FromActivePower(0, 0.8, Reactivity.Inductive));
        Assert.Throws<ArgumentOutOfRangeException>(() => PowerTriangle.FromApparentPower(0, 0.8, Reactivity.Inductive));
    }

    // AcPower: compensation

    /// <summary>
    /// The load 8 kW + j6 kvar. To cos φ = 1 the bank takes all 6 kvar. To cos φ = 0.8 capacitive it must take
    /// 6 + 6 = 12 kvar, which overcompensates.
    /// </summary>
    [Fact]
    public void ACapacitiveTargetNeedsMoreCompensationThanUnity()
    {
        PowerTriangle load = PowerTriangle.FromActivePower(8e3, 0.8, Reactivity.Inductive);

        Assert.Equal(6e3, AcPower.CompensationVar(load, 1, Reactivity.Inductive), 1e-9);
        Assert.Equal(12e3, AcPower.CompensationVar(load, 0.8, Reactivity.Capacitive), 1e-9);
    }

    /// <summary>
    /// A target cos φ = 0.6 below the load's 0.8 needs Q₂ = 8 kW · 0.8/0.6 = 10.667 kvar, so Q_C = 6 − 10.667 = −4.667 kvar.
    /// A capacitive load 8 kW − j6 kvar compensated to cos φ = 1 gives Q_C = −6 kvar. Negative means a reactor.
    /// </summary>
    [Fact]
    public void AWorseTargetOrACapacitiveLoadGivesANegativeCompensation()
    {
        PowerTriangle inductive = PowerTriangle.FromActivePower(8e3, 0.8, Reactivity.Inductive);
        PowerTriangle capacitive = PowerTriangle.FromActivePower(8e3, 0.8, Reactivity.Capacitive);

        Assert.Equal(6e3 - 8e3 * 0.8 / 0.6, AcPower.CompensationVar(inductive, 0.6, Reactivity.Inductive), 1e-9);
        Assert.Equal(-6e3, AcPower.CompensationVar(capacitive, 1, Reactivity.Inductive), 1e-9);
    }

    /// <summary>
    /// Single-phase: C = Q_C / (ω·U²) = 1 kvar / (2π · 50 Hz · (230 V)²) = 60.172 µF. The connection does not matter.
    /// </summary>
    [Fact]
    public void ASinglePhaseCapacitorIgnoresTheConnection()
    {
        double delta = AcPower.CompensationCapacitanceFarad(PhaseSystem.SinglePhase, ThreePhaseConnection.Delta, 1e3, 230, 50);
        double star = AcPower.CompensationCapacitanceFarad(PhaseSystem.SinglePhase, ThreePhaseConnection.Star, 1e3, 230, 50);

        AssertRelative(1e3 / (2 * Math.PI * 50 * 230 * 230), delta);
        Assert.Equal(60.172e-6, delta, 0.001e-6);
        Assert.Equal(delta, star);
    }

    /// <summary>
    /// In star each of the three capacitors takes Q_C/3 at U/√3: C = (Q_C/3) / (ω·U²/3) = Q_C / (ω·U²).
    /// 30 kvar at 400 V, 50 Hz give 596.83 µF in star and 198.94 µF in delta.
    /// </summary>
    [Theory]
    [InlineData(ThreePhaseConnection.Star, 596.831e-6)]
    [InlineData(ThreePhaseConnection.Delta, 198.944e-6)]
    public void EachThreePhaseConnectionGivesItsCapacitance(ThreePhaseConnection connection, double capacitanceFarad)
    {
        double capacitance = AcPower.CompensationCapacitanceFarad(PhaseSystem.ThreePhase, connection, 30e3, 400, 50);

        Assert.Equal(capacitanceFarad, capacitance, 0.001e-6);
    }

    [Theory]
    [InlineData(0, 400, 50)]
    [InlineData(-1e3, 400, 50)]
    [InlineData(1e3, 0, 50)]
    [InlineData(1e3, 400, 0)]
    public void ACompensationThatIsNotPositiveIsRejected(double compensationVar, double voltageVolt, double frequencyHz)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            AcPower.CompensationCapacitanceFarad(PhaseSystem.ThreePhase, ThreePhaseConnection.Delta, compensationVar, voltageVolt, frequencyHz));
    }

    // Resonance: series

    /// <summary>
    /// L = 10 mH, C = 100 µF, R = 10 Ω: ω₀ = 1000 1/s, Z₀ = 10 Ω and Q = 1. The corners are f₀·(√(5/4) ∓ 1/2),
    /// the golden ratio 1.618 and its inverse 0.618.
    /// </summary>
    [Fact]
    public void ASeriesCircuitWithQOneHasItsCornersAtTheGoldenRatio()
    {
        var resonance = new Resonance(NetworkTopology.Series, 10, 10e-3, 100e-6);
        double golden = (1 + Math.Sqrt(5)) / 2;

        AssertRelative(OmegaThousandHz, resonance.ResonanceHz);
        AssertRelative(10, resonance.CharacteristicOhm);
        AssertRelative(1, resonance.QualityFactor);
        AssertRelative(OmegaThousandHz, resonance.BandwidthHz);
        AssertRelative(OmegaThousandHz / golden, resonance.LowerCornerHz);
        AssertRelative(OmegaThousandHz * golden, resonance.UpperCornerHz);
        Assert.Equal(10, resonance.ResonanceImpedanceOhm);
    }

    /// <summary>
    /// Q = 0.5 is critical damping (ζ = 1/(2Q) = 1) with R = 2·Z₀ = 20 Ω. The corners still exist:
    /// f₀·(√2 ∓ 1) = 0.41421·f₀ and 2.41421·f₀.
    /// </summary>
    [Fact]
    public void ACriticallyDampedSeriesCircuitStillHasBothCorners()
    {
        var resonance = new Resonance(NetworkTopology.Series, 20, 10e-3, 100e-6);

        AssertRelative(0.5, resonance.QualityFactor);
        AssertRelative(OmegaThousandHz * (Math.Sqrt(2) - 1), resonance.LowerCornerHz);
        AssertRelative(OmegaThousandHz * (Math.Sqrt(2) + 1), resonance.UpperCornerHz);
    }

    [Fact]
    public void ALosslessSeriesCircuitHasAnInfiniteQAndNoBand()
    {
        var resonance = new Resonance(NetworkTopology.Series, 0, 10e-3, 100e-6);

        Assert.True(double.IsPositiveInfinity(resonance.QualityFactor));
        Assert.Equal(0, resonance.BandwidthHz);
        Assert.Equal(resonance.ResonanceHz, resonance.LowerCornerHz);
        Assert.Equal(resonance.ResonanceHz, resonance.UpperCornerHz);
        Assert.Equal(0, resonance.ResonanceImpedanceOhm);
    }

    [Fact]
    public void ASeriesCircuitWithoutRIsRejected()
    {
        Assert.Throws<ArgumentException>(() => new Resonance(NetworkTopology.Series, null, 10e-3, 100e-6));
    }

    // Resonance: parallel

    /// <summary>
    /// The same parts in parallel with R = 10 Ω: Q = R/Z₀ = 1, so the band is the same as in series.
    /// </summary>
    [Fact]
    public void AParallelCircuitHasQEqualToRByZ0()
    {
        var resonance = new Resonance(NetworkTopology.Parallel, 10, 10e-3, 100e-6);
        double golden = (1 + Math.Sqrt(5)) / 2;

        AssertRelative(1, resonance.QualityFactor);
        AssertRelative(OmegaThousandHz / golden, resonance.LowerCornerHz);
        AssertRelative(OmegaThousandHz * golden, resonance.UpperCornerHz);
        Assert.Equal(10, resonance.ResonanceImpedanceOhm);
    }

    /// <summary>
    /// |Z| = R/√2 at both corners of a parallel RLC circuit. With R = 100 Ω, Z₀ = 10 Ω, Q = 10.
    /// </summary>
    [Fact]
    public void AParallelCircuitIsThreeDecibelDownAtItsCorners()
    {
        var resonance = new Resonance(NetworkTopology.Parallel, 100, 10e-3, 100e-6);

        AssertRelative(100 / Math.Sqrt(2), resonance.Network.ImpedanceAt(resonance.LowerCornerHz).Magnitude);
        AssertRelative(100 / Math.Sqrt(2), resonance.Network.ImpedanceAt(resonance.UpperCornerHz).Magnitude);
    }

    [Fact]
    public void ALosslessParallelCircuitHasAnInfiniteQAndImpedance()
    {
        var resonance = new Resonance(NetworkTopology.Parallel, null, 10e-3, 100e-6);

        Assert.True(double.IsPositiveInfinity(resonance.QualityFactor));
        Assert.True(double.IsPositiveInfinity(resonance.ResonanceImpedanceOhm));
        Assert.Equal(resonance.ResonanceHz, resonance.UpperCornerHz);
        Assert.Equal(0, resonance.BandwidthHz);
    }

    /// <summary>
    /// R = 0 across a parallel circuit shorts it, so it has no resonance. A lossless parallel circuit has no R at all.
    /// </summary>
    [Fact]
    public void AParallelCircuitWithZeroOhmIsRejected()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new Resonance(NetworkTopology.Parallel, 0, 10e-3, 100e-6));
    }

    // Resonance: coil parallel to capacitor

    /// <summary>
    /// R = 6 Ω, L = 10 mH, C = 100 µF: ω₀² = 1/(LC) − R²/L² = 1e6 − 360000 = 640000 1/s², so ω₀ = 800 1/s.
    /// Q = ω₀·L/R = 8/6 = 1.3333, and Z(f₀) = L/(R·C) = 16.667 Ω = (1 + Q²)·R.
    /// </summary>
    [Fact]
    public void ACoilParallelToACapacitorResonatesBelowTheUndampedFrequency()
    {
        var resonance = new Resonance(NetworkTopology.CoilParallelCapacitor, 6, 10e-3, 100e-6);

        AssertRelative(800 / (2 * Math.PI), resonance.ResonanceHz);
        AssertRelative(OmegaThousandHz, resonance.UndampedHz);
        AssertRelative(4.0 / 3, resonance.QualityFactor);
        AssertRelative(50.0 / 3, resonance.ResonanceImpedanceOhm);
        AssertRelative((1 + 16.0 / 9) * 6, resonance.ResonanceImpedanceOhm);
        AssertComplex(new Complex(50.0 / 3, 0), resonance.Network.ImpedanceAt(resonance.ResonanceHz));
    }

    [Fact]
    public void ALosslessCoilResonatesAtTheUndampedFrequency()
    {
        var resonance = new Resonance(NetworkTopology.CoilParallelCapacitor, 0, 10e-3, 100e-6);

        Assert.Equal(resonance.UndampedHz, resonance.ResonanceHz);
        Assert.True(double.IsPositiveInfinity(resonance.QualityFactor));
        Assert.True(double.IsPositiveInfinity(resonance.ResonanceImpedanceOhm));
    }

    /// <summary>
    /// The coil circuit only resonates for R &lt; Z₀ = 10 Ω. R = Z₀ is the boundary, where ω₀ = 0.
    /// </summary>
    [Fact]
    public void ACoilResistanceOfZ0OrMoreIsRejected()
    {
        Assert.Throws<ArgumentException>(() => new Resonance(NetworkTopology.CoilParallelCapacitor, 10, 10e-3, 100e-6));
        Assert.Throws<ArgumentException>(() => new Resonance(NetworkTopology.CoilParallelCapacitor, 11, 10e-3, 100e-6));
        Assert.Throws<ArgumentException>(() => new Resonance(NetworkTopology.CoilParallelCapacitor, null, 10e-3, 100e-6));
    }

    /// <summary>
    /// Just below the boundary: R = 9.99 Ω gives ω₀ = √(1e6 − 99.8001e4) = √1999 = 44.71 1/s.
    /// </summary>
    [Fact]
    public void ACoilResistanceJustBelowZ0GivesALowResonance()
    {
        var resonance = new Resonance(NetworkTopology.CoilParallelCapacitor, 9.99, 10e-3, 100e-6);

        AssertRelative(Math.Sqrt(1e6 - 9.99 * 9.99 / 1e-4) / (2 * Math.PI), resonance.ResonanceHz, 1e-6);
    }

    // Resonance: invalid parts

    [Theory]
    [InlineData(NetworkTopology.Series)]
    [InlineData(NetworkTopology.Parallel)]
    [InlineData(NetworkTopology.CoilParallelCapacitor)]
    public void ZeroLOrCOrANegativeRIsRejected(NetworkTopology topology)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new Resonance(topology, 1, 0, 100e-6));
        Assert.Throws<ArgumentOutOfRangeException>(() => new Resonance(topology, 1, 10e-3, 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => new Resonance(topology, -1, 10e-3, 100e-6));
    }

    [Theory]
    [InlineData(NetworkTopology.Series)]
    [InlineData(NetworkTopology.Parallel)]
    [InlineData(NetworkTopology.CoilParallelCapacitor)]
    public void TheNetworkOfAResonanceKeepsItsTopology(NetworkTopology topology)
    {
        var resonance = new Resonance(topology, 1, 10e-3, 100e-6);

        Assert.Equal(topology, resonance.Network.Topology);
        Assert.Equal(10e-3, resonance.Network.InductanceHenry);
    }

    // FirstOrderFilter: filter type

    /// <summary>
    /// At f = f_c: H_LP = 1/(1 + j) = 0.5 − j0.5 and H_HP = j/(1 + j) = 0.5 + j0.5.
    /// </summary>
    [Fact]
    public void AtTheCornerLowPassAndHighPassAreConjugates()
    {
        AssertComplex(new Complex(0.5, -0.5), FirstOrderFilter.Transfer(FilterType.LowPass, 1e3, 1e3), 1e-15);
        AssertComplex(new Complex(0.5, 0.5), FirstOrderFilter.Transfer(FilterType.HighPass, 1e3, 1e3), 1e-15);
    }

    /// <summary>
    /// 1/(1 + jΩ) + jΩ/(1 + jΩ) = 1 at every frequency, so the two outputs add up to the input.
    /// </summary>
    [Theory]
    [InlineData(1)]
    [InlineData(314)]
    [InlineData(1e3)]
    [InlineData(1e6)]
    public void LowPassAndHighPassAddUpToOne(double frequencyHz)
    {
        Complex sum = FirstOrderFilter.Transfer(FilterType.LowPass, frequencyHz, 1e3) + FirstOrderFilter.Transfer(FilterType.HighPass, frequencyHz, 1e3);

        AssertComplex(Complex.One, sum, 1e-12);
    }

    /// <summary>
    /// A decade below the corner the high-pass has φ = 90° − arctan 0.1 = 84.29°. A decade above, the low-pass is
    /// at −84.29° and the high-pass at arctan 0.1 = 5.71°.
    /// </summary>
    [Fact]
    public void ThePhaseOfBothTypesMovesFrom90DegreeTo0AndFrom0ToMinus90()
    {
        double small = Phasor.ToDegree(Math.Atan(0.1));

        Assert.Equal(90 - small, FirstOrderFilter.PhaseDegree(FilterType.HighPass, 100, 1e3), 1e-9);
        Assert.Equal(small, FirstOrderFilter.PhaseDegree(FilterType.HighPass, 10e3, 1e3), 1e-9);
        Assert.Equal(-small, FirstOrderFilter.PhaseDegree(FilterType.LowPass, 100, 1e3), 1e-9);
        Assert.Equal(small - 90, FirstOrderFilter.PhaseDegree(FilterType.LowPass, 10e3, 1e3), 1e-9);
    }

    /// <summary>
    /// Three decades into the stopband: −(60 + 10·lg(1 + 1e-6)) = −60.00000434 dB. Three decades into the passband:
    /// −10·lg(1 + 1e-6) = −4.343e-6 dB.
    /// </summary>
    [Theory]
    [InlineData(FilterType.LowPass, 1e6, -60.00000434)]
    [InlineData(FilterType.HighPass, 1, -60.00000434)]
    [InlineData(FilterType.LowPass, 1, -4.343e-6)]
    [InlineData(FilterType.HighPass, 1e6, -4.343e-6)]
    public void ThreeDecadesFromTheCornerTheGainIsKnown(FilterType type, double frequencyHz, double gainDb)
    {
        Assert.Equal(gainDb, FirstOrderFilter.GainDb(type, frequencyHz, 1e3), 1e-8);
    }

    /// <summary>
    /// GainDb switches its formula at f = f_c. Just below and just above, the gain is −3.0103 dB within the slope
    /// of 10/ln 10 · 2n/(1 + n²) = 4.34 dB per unit of n, so 1e-9 of n changes it by about 4e-9 dB.
    /// </summary>
    [Theory]
    [InlineData(FilterType.LowPass)]
    [InlineData(FilterType.HighPass)]
    public void TheGainIsContinuousWhereItsFormulaSwitches(FilterType type)
    {
        double atCorner = FirstOrderFilter.GainDb(type, 1e3, 1e3);

        Assert.Equal(-10 * Math.Log10(2), atCorner, 1e-12);
        Assert.Equal(atCorner, FirstOrderFilter.GainDb(type, 1e3 * (1 - 1e-9), 1e3), 1e-8);
        Assert.Equal(atCorner, FirstOrderFilter.GainDb(type, 1e3 * (1 + 1e-9), 1e3), 1e-8);
    }

    [Theory]
    [InlineData(FilterType.LowPass)]
    [InlineData(FilterType.HighPass)]
    public void AFrequencyOrCornerThatIsNotPositiveIsRejectedByEveryFilterMethod(FilterType type)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => FirstOrderFilter.Transfer(type, 0, 1e3));
        Assert.Throws<ArgumentOutOfRangeException>(() => FirstOrderFilter.Transfer(type, 1e3, 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => FirstOrderFilter.PhaseDegree(type, -1, 1e3));
        Assert.Throws<ArgumentOutOfRangeException>(() => FirstOrderFilter.GainDb(type, 0, 1e3));
        Assert.Throws<ArgumentOutOfRangeException>(() => FirstOrderFilter.GainDb(type, -1e3, 1e3));
        Assert.Throws<ArgumentOutOfRangeException>(() => FirstOrderFilter.GainDb(type, 1e3, double.NaN));
    }

    // FirstOrderFilter: RC and RL parts

    /// <summary>
    /// RC: f_c = 1/(2π · 10 Ω · 100 µF) = 159.155 Hz. RL: f_c = R/(2π·L) = 10 Ω/(2π · 10 mH) = 159.155 Hz.
    /// Both have τ = 1 ms, so the same corner.
    /// </summary>
    [Fact]
    public void RcAndRlWithTheSameTimeConstantHaveTheSameCorner()
    {
        AssertRelative(OmegaThousandHz, FirstOrderFilter.CornerFromRc(10, 100e-6));
        AssertRelative(OmegaThousandHz, FirstOrderFilter.CornerFromRl(10, 10e-3));
        AssertRelative(100e-6, FirstOrderFilter.CapacitanceForCorner(OmegaThousandHz, 10));
        AssertRelative(10e-3, FirstOrderFilter.InductanceForCorner(OmegaThousandHz, 10));
    }

    // FirstOrderFilter: load R_L across the output

    /// <summary>
    /// R ∥ R_L = 1/(1/1 kΩ + 1/1 kΩ) = 500 Ω. Without a load the resistance stays R.
    /// </summary>
    [Fact]
    public void TheLoadLiesParallelToR()
    {
        Assert.Equal(500, FirstOrderFilter.LoadedResistanceOhm(1e3, 1e3), 1e-9);
        Assert.Equal(1e3, FirstOrderFilter.LoadedResistanceOhm(1e3, null));
        AssertRelative(1e300 / 2, FirstOrderFilter.LoadedResistanceOhm(1e300, 1e300));
    }

    /// <summary>
    /// R = 1 kΩ and R_L = 3 kΩ: where R is the series part (RC low-pass, RL high-pass), K = 3/(1 + 3) = 0.75.
    /// Where C or L is the series part, R_L only lies parallel to R, so K = 1.
    /// </summary>
    [Theory]
    [InlineData(FilterParts.Rc, FilterType.LowPass, 0.75)]
    [InlineData(FilterParts.Rc, FilterType.HighPass, 1)]
    [InlineData(FilterParts.Rl, FilterType.LowPass, 1)]
    [InlineData(FilterParts.Rl, FilterType.HighPass, 0.75)]
    public void TheLoadLowersThePassbandOnlyWhereRIsInSeries(FilterParts parts, FilterType type, double passbandGain)
    {
        Assert.Equal(passbandGain, FirstOrderFilter.PassbandGain(parts, type, 1e3, 3e3), 1e-12);
        Assert.Equal(1, FirstOrderFilter.PassbandGain(parts, type, 1e3, null));
    }

    /// <summary>
    /// The loaded divider worked directly: H = Z_out / (Z_series + Z_out) with Z_out = Z_shunt ∥ R_L, for R = 1 kΩ,
    /// C = 1 µF or L = 0.5 H, R_L = 1 kΩ and f = 200 Hz. It must equal K·H(f/f_c) with f_c from R ∥ R_L = 500 Ω.
    /// </summary>
    [Theory]
    [InlineData(FilterParts.Rc, FilterType.LowPass)]
    [InlineData(FilterParts.Rc, FilterType.HighPass)]
    [InlineData(FilterParts.Rl, FilterType.LowPass)]
    [InlineData(FilterParts.Rl, FilterType.HighPass)]
    public void TheLoadedTransferMatchesTheLoadedDivider(FilterParts parts, FilterType type)
    {
        const double resistance = 1e3;
        const double load = 1e3;
        const double frequency = 200;
        double omega = 2 * Math.PI * frequency;
        Complex reactive = parts == FilterParts.Rc ? new Complex(0, -1 / (omega * 1e-6)) : new Complex(0, omega * 0.5);
        bool isResistorInSeries = (parts == FilterParts.Rc) == (type == FilterType.LowPass);
        Complex inSeries = isResistorInSeries ? resistance : reactive;
        Complex acrossOutput = Phasor.Parallel(isResistorInSeries ? reactive : resistance, load);
        Complex divider = acrossOutput / (inSeries + acrossOutput);

        double loaded = FirstOrderFilter.LoadedResistanceOhm(resistance, load);
        double corner = parts == FilterParts.Rc ? FirstOrderFilter.CornerFromRc(loaded, 1e-6) : FirstOrderFilter.CornerFromRl(loaded, 0.5);
        double gain = FirstOrderFilter.PassbandGain(parts, type, resistance, load);

        AssertComplex(divider, FirstOrderFilter.Transfer(type, frequency, corner, gain), 1e-12);
        Assert.Equal(20 * Math.Log10(divider.Magnitude), FirstOrderFilter.GainDb(type, frequency, corner, gain), 1e-9);
        Assert.Equal(Phasor.AngleDegree(divider), FirstOrderFilter.PhaseDegree(type, frequency, corner), 1e-9);
    }

    /// <summary>
    /// RC low-pass with R = R_L = 1 kΩ and C = 1 µF: f_c = 1/(2π · 500 Ω · 1 µF) = 318.31 Hz and K = 0.5.
    /// At f_c the gain is 20·lg 0.5 − 10·lg 2 = −6.0206 − 3.0103 = −9.0309 dB. Three decades above it is
    /// −6.0206 − 60.0000043 = −66.0206 dB.
    /// </summary>
    [Fact]
    public void ALoadedLowPassIsThreeDecibelBelowItsPassbandAtTheCorner()
    {
        double corner = FirstOrderFilter.CornerFromRc(FirstOrderFilter.LoadedResistanceOhm(1e3, 1e3), 1e-6);
        double gain = FirstOrderFilter.PassbandGain(FilterParts.Rc, FilterType.LowPass, 1e3, 1e3);

        Assert.Equal(318.310, corner, 1e-3);
        Assert.Equal(-9.0309, FirstOrderFilter.GainDb(FilterType.LowPass, corner, corner, gain), 1e-4);
        Assert.Equal(-66.0206, FirstOrderFilter.GainDb(FilterType.LowPass, 1000 * corner, corner, gain), 1e-4);
        Assert.Equal(0.5 / Math.Sqrt(2), FirstOrderFilter.Transfer(FilterType.LowPass, corner, corner, gain).Magnitude, 1e-12);
    }

    [Fact]
    public void ALoadOrPassbandGainThatIsNotPositiveIsRejected()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => FirstOrderFilter.LoadedResistanceOhm(1e3, 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => FirstOrderFilter.PassbandGain(FilterParts.Rc, FilterType.LowPass, 1e3, -1));
        Assert.Throws<ArgumentOutOfRangeException>(() => FirstOrderFilter.Transfer(FilterType.LowPass, 1e3, 1e3, 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => FirstOrderFilter.GainDb(FilterType.HighPass, 1e3, 1e3, double.NaN));
    }

    [Fact]
    public void ZeroPartsAreRejected()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => FirstOrderFilter.CornerFromRc(0, 1e-6));
        Assert.Throws<ArgumentOutOfRangeException>(() => FirstOrderFilter.CornerFromRc(1e3, 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => FirstOrderFilter.CornerFromRl(1e3, 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => FirstOrderFilter.CapacitanceForCorner(0, 1e3));
        Assert.Throws<ArgumentOutOfRangeException>(() => FirstOrderFilter.InductanceForCorner(1e3, 0));
    }

    /// <summary>
    /// 1/(2π · 1e-200 Ω · 1e-200 F) overflows to infinity, which is rejected instead of returned.
    /// </summary>
    [Fact]
    public void ACornerThatOverflowsIsRejected()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => FirstOrderFilter.CornerFromRc(1e-200, 1e-200));
        Assert.Throws<ArgumentOutOfRangeException>(() => FirstOrderFilter.CornerFromRl(1e200, 1e-200));
    }

    // Phasor

    /// <summary>
    /// 230 V ∠ −120° = 230·(cos 120° − j·sin 120°) = −115 − j199.186 V.
    /// </summary>
    [Fact]
    public void APolarPhasorConvertsToCartesian()
    {
        AssertComplex(new Complex(-115, -199.18584287042088), Phasor.FromPolar(230, -120), 1e-9);
        AssertComplex(new Complex(0, 10), Phasor.FromPolar(10, 90), 1e-12);
    }

    [Fact]
    public void TheAngleLiesBetweenMinus180And180Degree()
    {
        Assert.Equal(180, Phasor.AngleDegree(new Complex(-1, 0)), 1e-12);
        Assert.Equal(-90, Phasor.AngleDegree(new Complex(0, -1)), 1e-12);
        Assert.Equal(-120, Phasor.AngleDegree(Phasor.FromPolar(1, 240)), 1e-9);
        Assert.Equal(Math.PI, Phasor.ToRadian(180), 1e-15);
    }

    [Fact]
    public void AnOpenCircuitDropsOutOfAParallelConnection()
    {
        var open = new Complex(double.PositiveInfinity, 0);

        Assert.Equal(new Complex(10, 5), Phasor.Parallel(open, new Complex(10, 5)));
        Assert.Equal(new Complex(10, 5), Phasor.Parallel(new Complex(10, 5), open));
        AssertComplex(new Complex(5, 0), Phasor.Parallel(10, 10), 1e-12);
        Assert.True(Phasor.IsOpen(new Complex(0, double.NegativeInfinity)));
        Assert.False(Phasor.IsFinite(new Complex(double.NaN, 0)));
    }

    /// <summary>
    /// j10 ∥ −j10: the product is 100 and the sum is 0, so the pair is an open circuit. Complex division by zero
    /// would give NaN, so the infinite impedance is returned directly.
    /// </summary>
    [Fact]
    public void TwoImpedancesThatCancelAreAnOpenCircuitInParallel()
    {
        Assert.True(Phasor.IsOpen(Phasor.Parallel(new Complex(0, 10), new Complex(0, -10))));
        Assert.True(Phasor.IsOpen(Phasor.Parallel(new Complex(3, 4), new Complex(-3, -4))));
    }

    [Fact]
    public void AShortCircuitShortsAParallelPairAlsoWithAnotherShort()
    {
        Assert.Equal(Complex.Zero, Phasor.Parallel(Complex.Zero, Complex.Zero));
        Assert.Equal(Complex.Zero, Phasor.Parallel(Complex.Zero, new Complex(0, -10)));
        Assert.Equal(Complex.Zero, Phasor.Parallel(new Complex(10, 5), Complex.Zero));
    }

    [Theory]
    [InlineData(double.NaN, 0)]
    [InlineData(1, double.PositiveInfinity)]
    public void APolarPhasorThatIsNotFiniteIsRejected(double magnitude, double angleDegree)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => Phasor.FromPolar(magnitude, angleDegree));
    }

    // Decibel

    [Fact]
    public void ZeroDecibelIsARatioOfOneAndMinus3DecibelIsHalfThePower()
    {
        Assert.Equal(1, Decibel.ToAmplitudeRatio(0));
        Assert.Equal(0.5, Decibel.ToPowerRatio(-10 * Math.Log10(2)), 1e-15);
        Assert.Equal(-6000, Decibel.FromAmplitudeRatio(1e-300), 1e-9);
    }

    // Resonance from f₀: the missing C or L. All use ω₀ = 10⁵ 1/s, so f₀ = 10⁵/(2π) Hz.

    private static readonly double ResonanceHz = 1e5 / (2 * Math.PI);

    /// <summary>
    /// Series and parallel RLC: C = 1/(ω₀²·L) = 1/(10¹⁰ · 1 mH) = 100 nF, and back L = 1/(ω₀²·C) = 1 mH.
    /// R does not move f₀, so it is ignored.
    /// </summary>
    [Theory]
    [InlineData(NetworkTopology.Series, 10.0)]
    [InlineData(NetworkTopology.Parallel, null)]
    public void AnRlcCircuitNeedsOneOverOmegaSquaredTimesTheOtherPart(NetworkTopology topology, double? resistance)
    {
        Assert.Equal(100e-9, Resonance.CapacitanceFor(topology, resistance, 1e-3, ResonanceHz), 1e-20);
        Assert.Equal(1e-3, Resonance.InductanceFor(topology, resistance, 100e-9, ResonanceHz), 1e-15);
    }

    /// <summary>
    /// The coil with L = 1 mH and R = 50 Ω has ω₀·L = 100 Ω, so C = L/((ω₀·L)² + R²) = 10⁻³/12500 = 80 nF.
    /// Check: 1/(L·C) − R²/L² = 1.25·10¹⁰ − 2.5·10⁹ = 10¹⁰ = ω₀².
    /// Back from C = 80 nF: X_C = 125 Ω, ω₀·L = 62.5 Ω + √(62.5² − 50²) Ω = 62.5 Ω + 37.5 Ω = 100 Ω, so L = 1 mH.
    /// </summary>
    [Fact]
    public void TheCoilCircuitFindsTheSameCoilAndCapacitorBothWays()
    {
        double capacitance = Resonance.CapacitanceFor(NetworkTopology.CoilParallelCapacitor, 50, 1e-3, ResonanceHz);
        Assert.Equal(80e-9, capacitance, 1e-20);
        Assert.Equal(ResonanceHz, new Resonance(NetworkTopology.CoilParallelCapacitor, 50, 1e-3, capacitance).ResonanceHz, 1e-9);

        Assert.Equal(1e-3, Resonance.InductanceFor(NetworkTopology.CoilParallelCapacitor, 50, 80e-9, ResonanceHz), 1e-15);
    }

    /// <summary>
    /// At R = X_C/2 the two roots meet at ω₀·L = X_C/2. With 80 nF, X_C/2 = 62.5 Ω, so L = 0.625 mH.
    /// Just above it there is no real root and no coil resonates at f₀.
    /// </summary>
    [Fact]
    public void TheCoilResistanceMayReachHalfTheCapacitiveReactance()
    {
        Assert.Equal(62.5, Resonance.LargestCoilResistanceOhm(80e-9, ResonanceHz), 1e-9);
        Assert.Equal(0.625e-3, Resonance.InductanceFor(NetworkTopology.CoilParallelCapacitor, 62.5, 80e-9, ResonanceHz), 1e-12);
        Assert.Throws<ArgumentOutOfRangeException>(() => Resonance.InductanceFor(NetworkTopology.CoilParallelCapacitor, 62.6, 80e-9, ResonanceHz));
    }

    [Fact]
    public void TheCoilCircuitNeedsItsResistanceToFindAPart()
    {
        Assert.Throws<ArgumentException>(() => Resonance.CapacitanceFor(NetworkTopology.CoilParallelCapacitor, null, 1e-3, ResonanceHz));
        Assert.Throws<ArgumentOutOfRangeException>(() => Resonance.CapacitanceFor(NetworkTopology.Series, 10, 0, ResonanceHz));
        Assert.Throws<ArgumentOutOfRangeException>(() => Resonance.InductanceFor(NetworkTopology.Series, 10, 100e-9, 0));
    }
}

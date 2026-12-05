using EeCalc.Core;

namespace EeCalc.Core.Tests;

/// <summary>
/// Every select option of the practice cards at the core level: materials, supply systems, breaker curves, motor
/// systems, rectifier circuits, battery load modes, E series and colour bands. Also the edge cases, the switch points
/// between two cases and the exceptions the core throws for invalid input. The expected values are worked by hand.
/// </summary>
public class PracticeOptionTests
{
    private static ConductorMaterial MaterialNamed(string name) => name == "Aluminium" ? ConductorMaterial.Aluminium : ConductorMaterial.Copper;

    // Conductor resistance

    /// <summary>
    /// 1 km of 1 mm² at 20 °C has ρ₂₀ · 1000 Ω: 17.2414 Ω for copper and 28.264 Ω for aluminium.
    /// </summary>
    [Theory]
    [InlineData("Copper", 17.2414)]
    [InlineData("Aluminium", 28.264)]
    public void EachMaterialGivesItsResistanceAtTwentyDegrees(string materialName, double ohm)
    {
        Assert.Equal(ohm, ConductorResistance.Ohm(MaterialNamed(materialName), 1000, 1, 20), 1e-4);
    }

    /// <summary>
    /// At 70 °C: copper 1 + 0.00393 · 50 = 1.1965, aluminium 1 + 0.00403 · 50 = 1.2015 times the value at 20 °C.
    /// </summary>
    [Theory]
    [InlineData("Copper", 1.1965)]
    [InlineData("Aluminium", 1.2015)]
    public void EachMaterialHasItsOwnTemperatureCoefficient(string materialName, double factor)
    {
        ConductorMaterial material = MaterialNamed(materialName);

        Assert.Equal(factor, material.ResistivityAt(70) / material.ResistivityOhmSquareMillimeterPerMeter, 1e-12);
    }

    /// <summary>
    /// The cross-section and the diameter options give the same conductor: d = √(4 · 2.5 mm² / π) = 1.78412 mm.
    /// </summary>
    [Fact]
    public void TheDiameterAndTheCrossSectionAreTheSameConductor()
    {
        Assert.Equal(1.78412, ConductorResistance.DiameterFromCrossSection(2.5), 1e-5);
        Assert.Equal(2.5, ConductorResistance.CrossSectionFromDiameter(ConductorResistance.DiameterFromCrossSection(2.5)), 1e-12);
        Assert.Equal(Math.PI / 4, ConductorResistance.CrossSectionFromDiameter(1), 1e-15);
    }

    /// <summary>
    /// T₀ = 1/α₂₀ − 20 K: 254.453 − 20 = 234.453 K for copper and 248.139 − 20 = 228.139 K for aluminium.
    /// </summary>
    [Theory]
    [InlineData("Copper", 234.4529)]
    [InlineData("Aluminium", 228.1390)]
    public void EachMaterialHasItsInferredZeroTemperature(string materialName, double zeroCelsius)
    {
        Assert.Equal(zeroCelsius, MaterialNamed(materialName).InferredZeroResistanceCelsius, 1e-4);
    }

    /// <summary>
    /// Just above −T₀ the linear model still gives a small positive resistance. Below −T₀ it would be negative.
    /// Copper at −234 °C: 1 + 0.00393 · (−254) = 0.00178. Aluminium at −228 °C: 1 + 0.00403 · (−248) = 0.00056.
    /// </summary>
    [Theory]
    [InlineData("Copper", -234, -250)]
    [InlineData("Aluminium", -228, -240)]
    public void ATemperatureBelowTheInferredZeroIsRejected(string materialName, double justAbove, double below)
    {
        ConductorMaterial material = MaterialNamed(materialName);

        Assert.True(ConductorResistance.Ohm(material, 1, 1, justAbove) > 0);
        Assert.Throws<ArgumentOutOfRangeException>(() => ConductorResistance.Ohm(material, 1, 1, below));
        Assert.Throws<ArgumentOutOfRangeException>(() => material.ResistivityAt(double.NaN));
    }

    /// <summary>
    /// The out-and-back option passes 2·l to the core: 100 m of 2.5 mm² copper at 70 °C have 0.825172 Ω,
    /// a line of 100 m out and back has 200 m and 1.650345 Ω.
    /// </summary>
    [Fact]
    public void OutAndBackDoublesTheResistance()
    {
        double one = ConductorResistance.Ohm(ConductorMaterial.Copper, 100, 2.5, 70);

        Assert.Equal(0.825172, one, 1e-6);
        Assert.Equal(1.650345, ConductorResistance.Ohm(ConductorMaterial.Copper, 200, 2.5, 70), 1e-6);
    }

    [Fact]
    public void ZeroLengthOrCrossSectionIsRejected()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => ConductorResistance.Ohm(ConductorMaterial.Copper, 0, 1, 20));
        Assert.Throws<ArgumentOutOfRangeException>(() => ConductorResistance.Ohm(ConductorMaterial.Copper, 1, 0, 20));
        Assert.Throws<ArgumentOutOfRangeException>(() => ConductorResistance.CrossSectionFromDiameter(0));
        Assert.Throws<ArgumentOutOfRangeException>(() => ConductorResistance.DiameterFromCrossSection(-1));
    }

    /// <summary>
    /// Resistance method with aluminium: 1.2 times the cold resistance at 20 °C gives 1.2 · 248.139 − 228.139 = 69.628 °C.
    /// An unchanged resistance gives the cold temperature back.
    /// </summary>
    [Fact]
    public void TheResistanceMethodUsesTheZeroOfTheChosenMaterial()
    {
        Assert.Equal(69.6278, ConductorResistance.TemperatureFromResistance(ConductorMaterial.Aluminium, 1, 20, 1.2), 1e-4);
        Assert.Equal(25, ConductorResistance.TemperatureFromResistance(ConductorMaterial.Copper, 3, 25, 3), 1e-12);
    }

    [Fact]
    public void TheResistanceMethodRejectsAColdTemperatureBelowTheModel()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => ConductorResistance.TemperatureFromResistance(ConductorMaterial.Copper, 1, -240, 1.2));
        Assert.Throws<ArgumentOutOfRangeException>(() => ConductorResistance.TemperatureFromResistance(ConductorMaterial.Copper, 0, 20, 1.2));
        Assert.Throws<ArgumentOutOfRangeException>(() => ConductorResistance.TemperatureFromResistance(ConductorMaterial.Copper, 1, 20, 0));
    }

    // Wire gauge

    [Fact]
    public void EveryGaugeFindsItselfFromItsOwnCrossSection()
    {
        for (int gauge = WireGauge.Largest; gauge <= WireGauge.Smallest; gauge++)
        {
            double area = WireGauge.CrossSectionSquareMillimeter(gauge);

            Assert.Equal(gauge, WireGauge.Nearest(area));
            Assert.Equal(gauge, WireGauge.AtLeast(area));
        }
    }

    /// <summary>
    /// The gauge is linear in log d and so in log A. So the switch point of the nearest gauge between 14 AWG (2.0809 mm²)
    /// and 13 AWG (2.6240 mm²) is the geometric mean √(2.0809 · 2.6240) = 2.3367 mm².
    /// </summary>
    [Fact]
    public void TheNearestGaugeSwitchesAtTheGeometricMeanOfTwoAreas()
    {
        double middle = Math.Sqrt(WireGauge.CrossSectionSquareMillimeter(14) * WireGauge.CrossSectionSquareMillimeter(13));

        Assert.Equal(2.3367, middle, 1e-4);
        Assert.Equal(14, WireGauge.Nearest(middle * (1 - 1e-6)));
        Assert.Equal(13, WireGauge.Nearest(middle * (1 + 1e-6)));
    }

    /// <summary>
    /// A hair more than the area of 14 AWG needs the next thicker wire, 13 AWG.
    /// </summary>
    [Fact]
    public void TheGaugeWithAtLeastTheAreaNeverHasLess()
    {
        double area14 = WireGauge.CrossSectionSquareMillimeter(14);

        Assert.Equal(14, WireGauge.AtLeast(area14 * (1 - 1e-6)));
        Assert.Equal(13, WireGauge.AtLeast(area14 * (1 + 1e-6)));
    }

    /// <summary>
    /// Above 4/0 AWG (107.22 mm²) no gauge has enough area, and the nearest stays 4/0. Below 40 AWG (0.00501 mm²)
    /// both give 40 AWG, which has more than the area.
    /// </summary>
    [Fact]
    public void TheEndsOfTheTableAreClamped()
    {
        Assert.Equal(107.22, WireGauge.CrossSectionSquareMillimeter(WireGauge.Largest), 1e-2);
        Assert.Null(WireGauge.AtLeast(120));
        Assert.Equal(WireGauge.Largest, WireGauge.Nearest(1000));
        Assert.Equal(WireGauge.Smallest, WireGauge.Nearest(1e-4));
        Assert.Equal(WireGauge.Smallest, WireGauge.AtLeast(1e-4));
        Assert.Throws<ArgumentOutOfRangeException>(() => WireGauge.Nearest(0));
    }

    [Theory]
    [InlineData(-4)]
    [InlineData(41)]
    public void AGaugeOutsideTheTableIsRejected(int gauge)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => WireGauge.DiameterMillimeter(gauge));
        Assert.Throws<ArgumentOutOfRangeException>(() => WireGauge.Name(gauge));
    }

    [Theory]
    [InlineData(1, "1")]
    [InlineData(40, "40")]
    [InlineData(0, "1/0")]
    [InlineData(-1, "2/0")]
    [InlineData(-2, "3/0")]
    [InlineData(-3, "4/0")]
    public void TheNameWritesTheAughtGaugesWithASlash(int gauge, string name)
    {
        Assert.Equal(name, WireGauge.Name(gauge));
    }

    [Theory]
    [InlineData("0", 0)]
    [InlineData("00", -1)]
    [InlineData("000", -2)]
    [InlineData("0000", -3)]
    [InlineData("1/0", 0)]
    [InlineData("2/0", -1)]
    [InlineData("3/0", -2)]
    [InlineData("4/0", -3)]
    [InlineData("1", 1)]
    [InlineData(" 12 ", 12)]
    [InlineData("40", 40)]
    public void EveryWrittenFormOfAGaugeIsRead(string text, int gauge)
    {
        Assert.True(WireGauge.TryParse(text, out int parsed));
        Assert.Equal(gauge, parsed);
    }

    [Theory]
    [InlineData("")]
    [InlineData("00000")]
    [InlineData("5/0")]
    [InlineData("0/0")]
    [InlineData("41")]
    [InlineData("-1")]
    [InlineData("+10")]
    [InlineData("1.5")]
    [InlineData("AWG")]
    public void AnInvalidGaugeIsNotRead(string text)
    {
        Assert.False(WireGauge.TryParse(text, out _));
    }

    /// <summary>
    /// 10 AWG has 5.26114 mm²: 0.0172414 / 5.26114 · 1000 = 3.2771 Ω/km in copper and 0.028264 / 5.26114 · 1000 = 5.3722 Ω/km
    /// in aluminium at 20 °C.
    /// </summary>
    [Theory]
    [InlineData("Copper", 3.2771)]
    [InlineData("Aluminium", 5.3722)]
    public void EachMaterialGivesTheResistancePerLengthOfAGauge(string materialName, double ohmPerKilometer)
    {
        double area = WireGauge.CrossSectionSquareMillimeter(10);

        Assert.Equal(ohmPerKilometer, ConductorResistance.Ohm(MaterialNamed(materialName), 1000, area, 20), 1e-4);
    }

    // Voltage drop

    /// <summary>
    /// 10 A over 100 m, ρ/A = 0.02/10 = 0.002 Ω/m, λ = 0.1 mΩ/m, cos φ = 0.8, sin φ = 0.6:
    /// R'·cos φ + λ·sin φ = 0.0016 + 0.00006 = 0.00166 Ω/m. DC ignores cos φ and λ: 2 · 10 · 100 · 0.002 = 4 V.
    /// Single-phase: 2 · 10 · 100 · 0.00166 = 3.32 V. Three-phase between the lines: √3 · 10 · 100 · 0.00166 = 2.87520 V.
    /// </summary>
    [Theory]
    [InlineData(SupplySystem.DirectCurrent, 4.0)]
    [InlineData(SupplySystem.SinglePhase, 3.32)]
    [InlineData(SupplySystem.ThreePhase, 2.875204)]
    public void EachSystemHasItsDropFactor(SupplySystem system, double dropVolt)
    {
        var drop = new VoltageDrop(system, 400, 10, 0.8, 100, 10, 0.02, 0.0001);

        Assert.Equal(dropVolt, drop.DropVolt, 1e-6);
        Assert.Equal(dropVolt / 4, drop.DropPercent, 1e-6);
        Assert.Equal(400 - dropVolt, drop.LoadVolt, 1e-6);
    }

    [Fact]
    public void ADirectCurrentCircuitHasNeitherPowerFactorNorReactance()
    {
        var drop = new VoltageDrop(SupplySystem.DirectCurrent, 24, 5, 0.5, 10, 2.5, 0.0225, 0.00008);

        Assert.Equal(1, drop.PowerFactor);
        Assert.Equal(0, drop.ReactanceOhmPerMeter);
        Assert.Equal(0.9, drop.DropVolt, 1e-12);
    }

    /// <summary>
    /// At cos φ = 1 the sine is zero, so the reactance does not count.
    /// </summary>
    [Fact]
    public void AtUnityPowerFactorTheReactanceDoesNotCount()
    {
        var withReactance = new VoltageDrop(SupplySystem.ThreePhase, 400, 32, 1, 50, 6, 0.0206, 0.001);
        var without = new VoltageDrop(SupplySystem.ThreePhase, 400, 32, 1, 50, 6, 0.0206, 0);

        Assert.Equal(without.DropVolt, withReactance.DropVolt, 1e-12);
    }

    /// <summary>
    /// The loss counts the conductors that carry the current. R = 0.02 · 100 / 10 = 0.2 Ω per conductor, 10 A:
    /// 2 · 100 A² · 0.2 Ω = 40 W for DC and single-phase, 3 · 100 A² · 0.2 Ω = 60 W for three-phase.
    /// </summary>
    [Theory]
    [InlineData(SupplySystem.DirectCurrent, 40)]
    [InlineData(SupplySystem.SinglePhase, 40)]
    [InlineData(SupplySystem.ThreePhase, 60)]
    public void EachSystemCountsItsConductorsInTheLoss(SupplySystem system, double lossWatt)
    {
        var drop = new VoltageDrop(system, 400, 10, 0.8, 100, 10, 0.02, 0.0001);

        Assert.Equal(0.2, drop.ConductorOhm, 1e-12);
        Assert.Equal(lossWatt, drop.LossWatt, 1e-9);
    }

    /// <summary>
    /// DC: 2400 W / 24 V = 100 A. Single-phase: 2300 W / (230 V · 0.5) = 20 A.
    /// Three-phase: 10 kW / (√3 · 400 V · 0.8) = 18.0422 A.
    /// </summary>
    [Theory]
    [InlineData(SupplySystem.DirectCurrent, 2400, 24, 0.5, 100)]
    [InlineData(SupplySystem.SinglePhase, 2300, 230, 0.5, 20)]
    [InlineData(SupplySystem.ThreePhase, 10000, 400, 0.8, 18.04220)]
    public void ThePowerOptionGivesTheCurrentOfEachSystem(SupplySystem system, double watt, double volt, double powerFactor, double ampere)
    {
        Assert.Equal(ampere, VoltageDrop.CurrentForPower(system, watt, volt, powerFactor), 1e-5);
    }

    /// <summary>
    /// Annex G of IEC 60364-5-52 takes 0.0225 Ω·mm²/m for copper and 0.036 Ω·mm²/m for aluminium. With the constants of
    /// this core this is θ = 20 + (0.0225 · 58 − 1) / 0.00393 = 97.61 °C for copper and
    /// θ = 20 + (0.036 / 0.028264 − 1) / 0.00403 = 87.92 °C for aluminium.
    /// </summary>
    [Theory]
    [InlineData("Copper", 97.608, 0.0225)]
    [InlineData("Aluminium", 87.917, 0.036)]
    public void TheFixedResistivityOfAnnexGMatchesAConductorTemperature(string materialName, double celsius, double resistivity)
    {
        Assert.Equal(resistivity, MaterialNamed(materialName).ResistivityAt(celsius), 1e-6);
    }

    /// <summary>
    /// IEC 60364-5-52, Annex G: ρ₁ = 1.25·ρ₂₀, given as 0.0225 Ω·mm²/m for copper and 0.036 Ω·mm²/m for aluminium.
    /// </summary>
    [Theory]
    [InlineData("Copper", 0.0225)]
    [InlineData("Aluminium", 0.036)]
    public void TheAnnexGOptionGivesTheFixedResistivity(string materialName, double resistivity)
    {
        Assert.Equal(resistivity, VoltageDrop.AnnexGResistivity(MaterialNamed(materialName)));
    }

    [Fact]
    public void AnnexGKnowsNoOtherMaterial()
    {
        Assert.Throws<ArgumentException>(() => VoltageDrop.AnnexGResistivity(new ConductorMaterial("Silver", 0.0159, 0.0038)));
    }

    /// <summary>
    /// DC ignores cos φ, so even 0 is accepted there: 2400 W / 24 V = 100 A, and the drop is 2 · 5 A · 10 m · 0.0225 / 2.5 = 0.9 V.
    /// </summary>
    [Fact]
    public void DirectCurrentAcceptsAnyPowerFactor()
    {
        Assert.Equal(100, VoltageDrop.CurrentForPower(SupplySystem.DirectCurrent, 2400, 24, 0), 1e-12);
        Assert.Equal(0.9, new VoltageDrop(SupplySystem.DirectCurrent, 24, 5, 0, 10, 2.5, 0.0225, 0).DropVolt, 1e-12);
        Assert.Throws<ArgumentOutOfRangeException>(() => VoltageDrop.CurrentForPower(SupplySystem.SinglePhase, 2300, 230, 0));
    }

    [Fact]
    public void WithoutCurrentThereIsNoDropAndNoLengthLimit()
    {
        var drop = new VoltageDrop(SupplySystem.SinglePhase, 230, 0, 0.9, 50, 1.5, 0.0225, 0.00008);

        Assert.Equal(0, drop.DropVolt);
        Assert.Equal(double.PositiveInfinity, drop.LongestLengthMeterFor(3));
        Assert.Equal(0.5, drop.SmallestCrossSectionFor(3));
    }

    /// <summary>
    /// A limit that the drop of 2.5 mm² meets exactly still takes 2.5 mm². A hair less needs the next size, 4 mm².
    /// </summary>
    [Fact]
    public void TheSmallestCrossSectionSwitchesExactlyAtTheLimit()
    {
        var drop = new VoltageDrop(SupplySystem.DirectCurrent, 24, 5, 1, 10, 2.5, 0.0225, 0);

        Assert.Equal(2.5, drop.SmallestCrossSectionFor(drop.DropPercent));
        Assert.Equal(4, drop.SmallestCrossSectionFor(drop.DropPercent * (1 - 1e-9)));
    }

    /// <summary>
    /// 100 A over 10 km of DC at 24 V: even 630 mm² drops 2 · 100 · 10000 · 0.0225 / 630 = 71.4 V, far above 3 %.
    /// </summary>
    [Fact]
    public void NoStandardCrossSectionIsEnoughForAVeryLongCable()
    {
        var drop = new VoltageDrop(SupplySystem.DirectCurrent, 24, 100, 1, 10000, 630, 0.0225, 0);

        Assert.Null(drop.SmallestCrossSectionFor(3));
    }

    [Theory]
    [InlineData(0.0)]
    [InlineData(1.01)]
    [InlineData(double.NaN)]
    public void APowerFactorOutsideZeroToOneIsRejected(double powerFactor)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new VoltageDrop(SupplySystem.SinglePhase, 230, 10, powerFactor, 10, 1.5, 0.0225, 0.00008));
    }

    [Fact]
    public void InvalidVoltageDropInputsAreRejected()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new VoltageDrop(SupplySystem.SinglePhase, 0, 10, 1, 10, 1.5, 0.0225, 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => new VoltageDrop(SupplySystem.SinglePhase, 230, -1, 1, 10, 1.5, 0.0225, 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => new VoltageDrop(SupplySystem.SinglePhase, 230, 10, 1, 0, 1.5, 0.0225, 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => new VoltageDrop(SupplySystem.SinglePhase, 230, 10, 1, 10, 0, 0.0225, 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => new VoltageDrop(SupplySystem.SinglePhase, 230, 10, 1, 10, 1.5, 0, 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => new VoltageDrop(SupplySystem.SinglePhase, 230, 10, 1, 10, 1.5, 0.0225, -1e-5));

        var drop = new VoltageDrop(SupplySystem.SinglePhase, 230, 10, 1, 10, 1.5, 0.0225, 0);
        Assert.Throws<ArgumentOutOfRangeException>(() => drop.SmallestCrossSectionFor(0));
        Assert.Throws<ArgumentOutOfRangeException>(() => drop.LongestLengthMeterFor(-3));
        Assert.Throws<ArgumentOutOfRangeException>(() => VoltageDrop.CurrentForPower(SupplySystem.ThreePhase, -1, 400, 0.9));
    }

    // Fault loop

    /// <summary>
    /// B16 needs 80 A, C16 160 A and D16 320 A. At 230 V with c_min = 0.95 the largest loop impedance is
    /// 218.5 V / I_a: 2.73125 Ω, 1.365625 Ω and 0.6828125 Ω.
    /// </summary>
    [Theory]
    [InlineData(BreakerCurve.B, 2.73125)]
    [InlineData(BreakerCurve.C, 1.365625)]
    [InlineData(BreakerCurve.D, 0.6828125)]
    public void EachCurveGivesItsLargestLoopImpedance(BreakerCurve curve, double ohm)
    {
        var loop = new FaultLoop(230, 0.3, ConductorMaterial.Copper, 30, 1.5, 1.5, 80);

        Assert.Equal(ohm, loop.MaximumLoopOhm(FaultLoop.TripAmpere(curve, 16)), 1e-12);
    }

    /// <summary>
    /// 20 m of 16 mm² aluminium at 80 °C behind Z_e = 0.2 Ω: ρ = 0.028264 · (1 + 0.00403 · 60) = 0.0350982 Ω·mm²/m,
    /// R_L = R_PE = 0.0438728 Ω, Z_s = 0.287746 Ω, I_k1 = 218.5 V / Z_s = 759.351 A.
    /// B63 needs 315 A: l_max = (218.5/315 − 0.2) Ω / 0.00438728 Ω/m = 112.519 m.
    /// </summary>
    [Fact]
    public void AnAluminiumCableUsesItsOwnResistivity()
    {
        var loop = new FaultLoop(230, 0.2, ConductorMaterial.Aluminium, 20, 16, 16, 80);

        Assert.Equal(0.0438728, loop.LineOhm, 1e-7);
        Assert.Equal(0.287746, loop.LoopOhm, 1e-6);
        Assert.Equal(759.351, loop.FaultAmpere, 1e-3);
        Assert.Equal(112.519, loop.MaximumLengthMeter(FaultLoop.TripAmpere(BreakerCurve.B, 63)), 1e-3);
    }

    /// <summary>
    /// A PE of 1.5 mm² with a line of 2.5 mm², 30 m of copper at 80 °C: R_L = 0.0213069 · 30 / 2.5 = 0.255683 Ω,
    /// R_PE = 0.426138 Ω, Z_s = 0.3 + 0.681821 = 0.981821 Ω, I_k1 = 222.546 A.
    /// C10 needs 100 A: l_max = (2.185 − 0.3) Ω / 0.0227274 Ω/m = 82.940 m.
    /// </summary>
    [Fact]
    public void ASmallerProtectiveConductorRaisesTheLoop()
    {
        var loop = new FaultLoop(230, 0.3, ConductorMaterial.Copper, 30, 2.5, 1.5, 80);

        Assert.Equal(0.255683, loop.LineOhm, 1e-6);
        Assert.Equal(0.426138, loop.ProtectiveOhm, 1e-6);
        Assert.Equal(0.981821, loop.LoopOhm, 1e-6);
        Assert.Equal(222.546, loop.FaultAmpere, 1e-3);
        Assert.Equal(82.940, loop.MaximumLengthMeter(FaultLoop.TripAmpere(BreakerCurve.C, 10)), 1e-3);
    }

    /// <summary>
    /// Without a supply impedance the loop is the cable alone: Z_s = 2 · 0.426138 Ω.
    /// </summary>
    [Fact]
    public void AZeroSupplyImpedanceLeavesTheCableAlone()
    {
        var loop = new FaultLoop(230, 0, ConductorMaterial.Copper, 30, 1.5, 1.5, 80);

        Assert.Equal(0.852276, loop.LoopOhm, 1e-6);
    }

    /// <summary>
    /// The longest cable is the switch point of the check: there the fault current equals the trip current.
    /// </summary>
    [Theory]
    [InlineData(BreakerCurve.B)]
    [InlineData(BreakerCurve.C)]
    [InlineData(BreakerCurve.D)]
    public void AtTheLongestLengthTheFaultCurrentEqualsTheTripCurrent(BreakerCurve curve)
    {
        double tripAmpere = FaultLoop.TripAmpere(curve, 10);
        double longest = new FaultLoop(230, 0.1, ConductorMaterial.Copper, 1, 2.5, 2.5, 80).MaximumLengthMeter(tripAmpere);
        var atLimit = new FaultLoop(230, 0.1, ConductorMaterial.Copper, longest, 2.5, 2.5, 80);

        Assert.Equal(tripAmpere, atLimit.FaultAmpere, tripAmpere * 1e-9);
    }

    /// <summary>
    /// D16 allows 0.6828 Ω. A supply of exactly that leaves no length, and more gives zero too, not a negative length.
    /// </summary>
    [Fact]
    public void ASupplyAtOrAboveTheLimitLeavesNoLength()
    {
        double tripAmpere = FaultLoop.TripAmpere(BreakerCurve.D, 16);

        Assert.Equal(0, new FaultLoop(230, 0.95 * 230 / tripAmpere, ConductorMaterial.Copper, 1, 1.5, 1.5, 80).MaximumLengthMeter(tripAmpere), 1e-9);
        Assert.Equal(0, new FaultLoop(230, 1, ConductorMaterial.Copper, 1, 1.5, 1.5, 80).MaximumLengthMeter(tripAmpere));
    }

    [Fact]
    public void InvalidFaultLoopInputsAreRejected()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new FaultLoop(0, 0.3, ConductorMaterial.Copper, 30, 1.5, 1.5, 80));
        Assert.Throws<ArgumentOutOfRangeException>(() => new FaultLoop(230, -0.1, ConductorMaterial.Copper, 30, 1.5, 1.5, 80));
        Assert.Throws<ArgumentOutOfRangeException>(() => new FaultLoop(230, 0.3, ConductorMaterial.Copper, 0, 1.5, 1.5, 80));
        Assert.Throws<ArgumentOutOfRangeException>(() => new FaultLoop(230, 0.3, ConductorMaterial.Copper, 30, 0, 1.5, 80));
        Assert.Throws<ArgumentOutOfRangeException>(() => new FaultLoop(230, 0.3, ConductorMaterial.Copper, 30, 1.5, 0, 80));
        Assert.Throws<ArgumentOutOfRangeException>(() => new FaultLoop(230, 0.3, ConductorMaterial.Copper, 30, 1.5, 1.5, -300));
        Assert.Throws<ArgumentOutOfRangeException>(() => FaultLoop.TripAmpere(BreakerCurve.B, 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => new FaultLoop(230, 0.3, ConductorMaterial.Copper, 30, 1.5, 1.5, 80).MaximumLoopOhm(0));
    }

    // Motor

    /// <summary>
    /// The same motor on single-phase draws √3 times the current: S / U against S / (√3 · U).
    /// 2.2 kW, 230 V, η = 0.8, cos φ = 0.9: I = 2200 / (0.8 · 0.9 · 230) = 13.2850 A single-phase and 7.67012 A three-phase.
    /// </summary>
    [Theory]
    [InlineData(PhaseSystem.SinglePhase, 13.28502)]
    [InlineData(PhaseSystem.ThreePhase, 7.670111)]
    public void EachSystemGivesItsRatedCurrent(PhaseSystem system, double ampere)
    {
        var motor = new Motor(system, 2200, 230, 0.8, 0.9);

        Assert.Equal(ampere, motor.RatedAmpere, 1e-5);
        Assert.Equal(2750, motor.InputWatt, 1e-9);
        Assert.Equal(550, motor.LossWatt, 1e-9);
    }

    /// <summary>
    /// η = 1 and cos φ = 1 are allowed: no losses, and S = P₁ with Q exactly zero.
    /// </summary>
    [Fact]
    public void AnIdealMotorHasNoLossAndNoReactivePower()
    {
        var motor = new Motor(PhaseSystem.ThreePhase, 1000, 400, 1, 1);

        Assert.Equal(0, motor.LossWatt);
        Assert.Equal(0, motor.ReactiveVar);
        Assert.Equal(1000, motor.ApparentVoltAmpere);
    }

    [Theory]
    [InlineData(0.0, 0.85)]
    [InlineData(1.01, 0.85)]
    [InlineData(double.NaN, 0.85)]
    [InlineData(0.9, 0.0)]
    [InlineData(0.9, 1.01)]
    public void AnEfficiencyOrPowerFactorOutsideZeroToOneIsRejected(double efficiency, double powerFactor)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new Motor(PhaseSystem.ThreePhase, 11e3, 400, efficiency, powerFactor));
    }

    [Fact]
    public void InvalidMotorInputsAreRejected()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new Motor(PhaseSystem.ThreePhase, 0, 400, 0.9, 0.85));
        Assert.Throws<ArgumentOutOfRangeException>(() => new Motor(PhaseSystem.ThreePhase, 11e3, 0, 0.9, 0.85));
        Assert.Throws<ArgumentOutOfRangeException>(() => Motor.TorqueNewtonMeter(11e3, 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => Motor.SynchronousSpeedPerMinute(1460, 0));
    }

    /// <summary>
    /// n_s = 60·f / p is the next synchronous speed at or above the rated speed. 50 Hz gives 3000, 1500, 1000, 750 and
    /// 600 1/min, 60 Hz gives 3600, 1800 and 1200 1/min.
    /// </summary>
    [Theory]
    [InlineData(2950, 50, 3000)]
    [InlineData(1480, 50, 1500)]
    [InlineData(980, 50, 1000)]
    [InlineData(730, 50, 750)]
    [InlineData(590, 50, 600)]
    [InlineData(750, 50, 750)]
    [InlineData(3500, 60, 3600)]
    [InlineData(1750, 60, 1800)]
    [InlineData(1160, 60, 1200)]
    [InlineData(3600, 60, 3600)]
    public void TheSynchronousSpeedIsTheNextAtOrAboveTheRatedSpeed(double speed, double frequency, double synchronous)
    {
        Assert.Equal(synchronous, Motor.SynchronousSpeedPerMinute(speed, frequency)!.Value, 1e-9);
    }

    /// <summary>
    /// The switch point between four and two poles at 50 Hz is 1500 1/min: just above it the next synchronous speed is
    /// 3000 1/min. Above 60·f there is none.
    /// </summary>
    [Fact]
    public void TheSynchronousSpeedSwitchesJustAboveAPoleSpeed()
    {
        Assert.Equal(1500, Motor.SynchronousSpeedPerMinute(1499.9, 50));
        Assert.Equal(3000, Motor.SynchronousSpeedPerMinute(1500.1, 50));
        Assert.Equal(3000, Motor.SynchronousSpeedPerMinute(2999.9, 50));
        Assert.Null(Motor.SynchronousSpeedPerMinute(3000.1, 50));
    }

    // Rectifier

    /// <summary>
    /// 12 V, 50 Hz, U_F = 0.7 V, 1 A. Bridge: two diodes, Û = 16.9706 − 1.4 = 15.5706 V, f_r = 100 Hz, U_R = 16.9706 V,
    /// I_F = 0.5 A each. Center tap: one diode, Û = 16.2706 V, f_r = 100 Hz, U_R = 33.9411 V, 0.5 A each.
    /// Half-wave: one diode, Û = 16.2706 V, f_r = 50 Hz, U_R = 33.9411 V, 1 A.
    /// </summary>
    [Theory]
    [InlineData(RectifierCircuit.Bridge, 2, 15.57056, 100, 16.97056, 0.5)]
    [InlineData(RectifierCircuit.CenterTap, 1, 16.27056, 100, 33.94113, 0.5)]
    [InlineData(RectifierCircuit.HalfWave, 1, 16.27056, 50, 33.94113, 1)]
    public void EachCircuitHasItsDiodesPeakAndRippleFrequency(
        RectifierCircuit circuit, int diodes, double peakVolt, double rippleHz, double reverseVolt, double diodeAmpere)
    {
        var rectifier = new Rectifier(circuit, 12, 50, 0.7, 1);

        Assert.Equal(diodes, rectifier.DiodesInPath);
        Assert.Equal(peakVolt, rectifier.PeakVolt, 1e-5);
        Assert.Equal(rippleHz, rectifier.RippleHz, 1e-12);
        Assert.Equal(reverseVolt, rectifier.ReverseVolt, 1e-5);
        Assert.Equal(diodeAmpere, rectifier.DiodeMeanAmpere, 1e-12);
        Assert.Equal(1 / (rippleHz * 4.7e-3), rectifier.RippleVolt(4.7e-3), 1e-9);
    }

    /// <summary>
    /// A bridge on 60 Hz has a ripple of 120 Hz. 1 A and 1 V ripple need 1 / 120 F = 8.333 mF.
    /// </summary>
    [Fact]
    public void SixtyHertzGivesARippleOfOneHundredTwentyHertz()
    {
        var rectifier = new Rectifier(RectifierCircuit.Bridge, 12, 60, 0.7, 1);

        Assert.Equal(120, rectifier.RippleHz, 1e-12);
        Assert.Equal(8.33333e-3, rectifier.CapacitanceFor(1), 1e-8);
    }

    [Fact]
    public void IdealDiodesKeepTheFullPeak()
    {
        Assert.Equal(12 * Math.Sqrt(2), new Rectifier(RectifierCircuit.Bridge, 12, 50, 0, 1).PeakVolt, 1e-12);
    }

    [Fact]
    public void WithoutLoadThereIsNoRipple()
    {
        var rectifier = new Rectifier(RectifierCircuit.Bridge, 12, 50, 0.7, 0);

        Assert.Equal(0, rectifier.RippleVolt(1e-6));
        Assert.Equal(rectifier.PeakVolt, rectifier.MeanVolt(1e-6));
        Assert.Equal(0, rectifier.CapacitanceFor(1));
    }

    /// <summary>
    /// The RMS of a sawtooth with 1 V peak to peak is 1 / (2·√3) = 0.288675 V.
    /// </summary>
    [Fact]
    public void TheRippleRmsIsThatOfASawtooth()
    {
        Assert.Equal(0.288675, Rectifier.RippleRmsVolt(1), 1e-6);
    }

    /// <summary>
    /// At 1 V RMS with U_F = √2/2 V the two diodes of a bridge take all of Û = √2 V, which is rejected. The single diode
    /// of a half-wave rectifier leaves √2/2 V.
    /// </summary>
    [Fact]
    public void DiodesThatTakeThePeakAreRejected()
    {
        double diodeVolt = Math.Sqrt(2) / 2;

        Assert.Throws<ArgumentException>(() => new Rectifier(RectifierCircuit.Bridge, 1, 50, diodeVolt, 1));
        Assert.Equal(diodeVolt, new Rectifier(RectifierCircuit.HalfWave, 1, 50, diodeVolt, 1).PeakVolt, 1e-12);
    }

    [Fact]
    public void InvalidRectifierInputsAreRejected()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new Rectifier(RectifierCircuit.Bridge, 0, 50, 0.7, 1));
        Assert.Throws<ArgumentOutOfRangeException>(() => new Rectifier(RectifierCircuit.Bridge, 12, 0, 0.7, 1));
        Assert.Throws<ArgumentOutOfRangeException>(() => new Rectifier(RectifierCircuit.Bridge, 12, 50, -0.1, 1));
        Assert.Throws<ArgumentOutOfRangeException>(() => new Rectifier(RectifierCircuit.Bridge, 12, 50, 0.7, -1));

        var rectifier = new Rectifier(RectifierCircuit.Bridge, 12, 50, 0.7, 1);
        Assert.Throws<ArgumentOutOfRangeException>(() => rectifier.RippleVolt(0));
        Assert.Throws<ArgumentOutOfRangeException>(() => rectifier.CapacitanceFor(0));
    }

    // Battery

    /// <summary>
    /// The power and the current option agree when P = U·I and η = 1: 4s2p of 3.6 V and 3 Ah has 14.4 V and 86.4 Wh.
    /// 2 A or 28.8 W at DoD = 0.8 both give 4.8 Ah / 2 A = 69.12 Wh / 28.8 W = 2.4 h.
    /// </summary>
    [Fact]
    public void ThePowerAndTheCurrentOptionAgree()
    {
        var pack = new BatteryPack(3.6, 3, 4, 2);

        Assert.Equal(2.4, pack.RuntimeHourAtCurrent(2, 0.8), 1e-12);
        Assert.Equal(2.4, pack.RuntimeHourAtPower(28.8, 0.8, 1), 1e-12);
    }

    /// <summary>
    /// One cell is the pack. At 1 C with the full depth of discharge it runs one hour.
    /// </summary>
    [Fact]
    public void OneCellAtOneCRunsOneHour()
    {
        var pack = new BatteryPack(3.2, 100, 1, 1);

        Assert.Equal(1, pack.CellCount);
        Assert.Equal(3.2, pack.Volt);
        Assert.Equal(100, pack.AmpereHour);
        Assert.Equal(1, pack.CRate(100), 1e-12);
        Assert.Equal(1, pack.RuntimeHourAtCurrent(100, 1), 1e-12);
        Assert.Equal(1, pack.ChargeHour(100, 1), 1e-12);
    }

    [Theory]
    [InlineData(0.0)]
    [InlineData(1.01)]
    [InlineData(double.NaN)]
    public void ADepthOrEfficiencyOutsideZeroToOneIsRejected(double fraction)
    {
        var pack = new BatteryPack(3.6, 3, 4, 2);

        Assert.Throws<ArgumentOutOfRangeException>(() => pack.RuntimeHourAtCurrent(1, fraction));
        Assert.Throws<ArgumentOutOfRangeException>(() => pack.RuntimeHourAtPower(10, fraction, 0.9));
        Assert.Throws<ArgumentOutOfRangeException>(() => pack.RuntimeHourAtPower(10, 0.8, fraction));
        Assert.Throws<ArgumentOutOfRangeException>(() => pack.ChargeHour(1, fraction));
    }

    /// <summary>
    /// The chemistry select sets the nominal cell voltage. A 12 V lead-acid battery has six cells of 2 V.
    /// </summary>
    [Theory]
    [InlineData(CellChemistry.LithiumIon, 3.6)]
    [InlineData(CellChemistry.LithiumIronPhosphate, 3.2)]
    [InlineData(CellChemistry.LeadAcid, 2.0)]
    [InlineData(CellChemistry.NickelMetalHydride, 1.2)]
    public void EachChemistryHasItsNominalCellVoltage(CellChemistry chemistry, double volt)
    {
        Assert.Equal(volt, BatteryPack.NominalCellVolt(chemistry));
    }

    [Fact]
    public void SixLeadAcidCellsMakeTwelveVolts()
    {
        Assert.Equal(12, new BatteryPack(BatteryPack.NominalCellVolt(CellChemistry.LeadAcid), 7, 6, 1).Volt, 1e-12);
        Assert.Throws<ArgumentOutOfRangeException>(() => BatteryPack.NominalCellVolt((CellChemistry)99));
    }

    [Fact]
    public void InvalidBatteryInputsAreRejected()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new BatteryPack(0, 3, 4, 2));
        Assert.Throws<ArgumentOutOfRangeException>(() => new BatteryPack(3.6, 0, 4, 2));
        Assert.Equal("seriesCount", Assert.Throws<ArgumentOutOfRangeException>(() => new BatteryPack(3.6, 3, 0, 2)).ParamName);
        Assert.Equal("parallelCount", Assert.Throws<ArgumentOutOfRangeException>(() => new BatteryPack(3.6, 3, 4, 0)).ParamName);
        Assert.Throws<ArgumentOutOfRangeException>(() => new BatteryPack(3.6, 3, 4, 2).CRate(-1));

        var pack = new BatteryPack(3.6, 3, 4, 2);
        Assert.Throws<ArgumentOutOfRangeException>(() => pack.RuntimeHourAtCurrent(0, 0.8));
        Assert.Throws<ArgumentOutOfRangeException>(() => pack.RuntimeHourAtPower(0, 0.8, 0.9));
        Assert.Throws<ArgumentOutOfRangeException>(() => pack.ChargeHour(0, 0.8));
    }

    // LED series resistor

    /// <summary>
    /// 12 V, three LEDs with 3.2 V, 15 mA: R = 2.4 V / 15 mA = 160 Ω. The next value at or above is 220 Ω in E6,
    /// 180 Ω in E12, 160 Ω in E24 and 162 Ω in E96. The current is 2.4 V / R: 10.909, 13.333, 15 and 14.815 mA.
    /// </summary>
    [Theory]
    [InlineData(ESeries.E6, 220, 10.90909e-3)]
    [InlineData(ESeries.E12, 180, 13.33333e-3)]
    [InlineData(ESeries.E24, 160, 15e-3)]
    [InlineData(ESeries.E96, 162, 14.81481e-3)]
    public void EachSeriesGivesTheNextResistorAndItsCurrent(ESeries series, double ohm, double ampere)
    {
        var led = new LedResistor(12, 3.2, 0.015, 3);
        double standard = StandardValue.NextAtOrAbove(led.ExactOhm, series);

        Assert.Equal(160, led.ExactOhm, 1e-9);
        Assert.Equal(ohm, standard, 1e-9);
        Assert.Equal(ampere, led.CurrentWith(standard), 1e-8);
    }

    /// <summary>
    /// The resistor and the LEDs share the supply power: P_R + P_LED = U_s·I. With 180 Ω: 12 V · 13.333 mA = 160 mW.
    /// The efficiency 9.6 / 12 = 80 % does not depend on the resistor.
    /// </summary>
    [Fact]
    public void TheResistorAndTheLedsShareTheSupplyPower()
    {
        var led = new LedResistor(12, 3.2, 0.015, 3);

        Assert.Equal(0.16, led.ResistorPowerWatt(180) + led.LedPowerWatt(180), 1e-12);
        Assert.Equal(0.8, led.Efficiency, 1e-12);
    }

    /// <summary>
    /// The switch point is U_s = n·U_F: 3 · 3 V = 9 V leaves nothing for the resistor and is rejected. 9.1 V leaves 0.1 V.
    /// </summary>
    [Fact]
    public void ASupplyEqualToTheForwardVoltagesIsRejected()
    {
        Assert.Throws<ArgumentException>(() => new LedResistor(9, 3, 0.02, 3));
        Assert.Equal(5, new LedResistor(9.1, 3, 0.02, 3).ExactOhm, 1e-9);
    }

    [Fact]
    public void InvalidLedInputsAreRejected()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new LedResistor(12, 3.2, 0.02, 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => new LedResistor(0, 3.2, 0.02, 1));
        Assert.Throws<ArgumentOutOfRangeException>(() => new LedResistor(12, 0, 0.02, 1));
        Assert.Throws<ArgumentOutOfRangeException>(() => new LedResistor(12, 3.2, 0, 1));
        Assert.Throws<ArgumentOutOfRangeException>(() => new LedResistor(12, 3.2, 0.02, 1).CurrentWith(0));
    }

    // E series

    [Theory]
    [InlineData(ESeries.E6, 6)]
    [InlineData(ESeries.E12, 12)]
    [InlineData(ESeries.E24, 24)]
    [InlineData(ESeries.E96, 96)]
    public void EachSeriesHasItsNumberOfValuesPerDecade(ESeries series, int count)
    {
        Assert.Equal(count, StandardValue.Between(100, 999.9, series).Count);
    }

    /// <summary>
    /// The nearest value switches at the geometric mean of two neighbours: √(82 · 100) = 90.554 in E12 and
    /// √(976 · 1000) = 987.927 in E96, where the next decade begins.
    /// </summary>
    [Theory]
    [InlineData(ESeries.E12, 90.5, 82)]
    [InlineData(ESeries.E12, 90.6, 100)]
    [InlineData(ESeries.E96, 987.9, 976)]
    [InlineData(ESeries.E96, 988, 1000)]
    public void TheNearestValueSwitchesAtTheGeometricMean(ESeries series, double value, double expected)
    {
        Assert.Equal(expected, StandardValue.Nearest(value, series), expected * 1e-9);
    }

    [Fact]
    public void AZeroOrNegativeValueHasNoStandardValue()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => StandardValue.Nearest(0, ESeries.E12));
        Assert.Throws<ArgumentOutOfRangeException>(() => StandardValue.NextAtOrAbove(-1, ESeries.E24));
        Assert.Throws<ArgumentOutOfRangeException>(() => StandardValue.Between(0, 10, ESeries.E6));
    }

    // Resistor colour code

    [Theory]
    [InlineData(BandColor.Black, 0)]
    [InlineData(BandColor.Brown, 1)]
    [InlineData(BandColor.Red, 2)]
    [InlineData(BandColor.Orange, 3)]
    [InlineData(BandColor.Yellow, 4)]
    [InlineData(BandColor.Green, 5)]
    [InlineData(BandColor.Blue, 6)]
    [InlineData(BandColor.Violet, 7)]
    [InlineData(BandColor.Grey, 8)]
    [InlineData(BandColor.White, 9)]
    public void EachDigitColourHasItsDigit(BandColor color, int digit)
    {
        Assert.Equal(digit, ResistorColorCode.Digit(color));
    }

    [Theory]
    [InlineData(BandColor.Gold)]
    [InlineData(BandColor.Silver)]
    public void GoldAndSilverAreNoDigits(BandColor color)
    {
        Assert.Null(ResistorColorCode.Digit(color));
        Assert.Throws<ArgumentException>(() => ResistorColorCode.Ohm([BandColor.Brown, color], BandColor.Black));
    }

    /// <summary>
    /// Brown, black and a multiplier: 10 · 10^m Ω with m = −2 for silver, −1 for gold and 0 to 9 for black to white.
    /// </summary>
    [Theory]
    [InlineData(BandColor.Silver, 0.1)]
    [InlineData(BandColor.Gold, 1)]
    [InlineData(BandColor.Black, 10)]
    [InlineData(BandColor.Brown, 100)]
    [InlineData(BandColor.Red, 1e3)]
    [InlineData(BandColor.Orange, 1e4)]
    [InlineData(BandColor.Yellow, 1e5)]
    [InlineData(BandColor.Green, 1e6)]
    [InlineData(BandColor.Blue, 1e7)]
    [InlineData(BandColor.Violet, 1e8)]
    [InlineData(BandColor.Grey, 1e9)]
    [InlineData(BandColor.White, 1e10)]
    public void EachMultiplierColourScalesTheDigits(BandColor multiplier, double ohm)
    {
        Assert.Equal(ohm, ResistorColorCode.Ohm([BandColor.Brown, BandColor.Black], multiplier), ohm * 1e-12);
    }

    /// <summary>
    /// The tolerance colours of IEC 60062:2016. Black and white have no tolerance.
    /// </summary>
    [Theory]
    [InlineData(BandColor.Brown, 1.0)]
    [InlineData(BandColor.Red, 2.0)]
    [InlineData(BandColor.Orange, 0.05)]
    [InlineData(BandColor.Yellow, 0.02)]
    [InlineData(BandColor.Green, 0.5)]
    [InlineData(BandColor.Blue, 0.25)]
    [InlineData(BandColor.Violet, 0.1)]
    [InlineData(BandColor.Grey, 0.01)]
    [InlineData(BandColor.Gold, 5.0)]
    [InlineData(BandColor.Silver, 10.0)]
    [InlineData(BandColor.Black, null)]
    [InlineData(BandColor.White, null)]
    public void EachToleranceColourHasItsTolerance(BandColor color, double? percent)
    {
        Assert.Equal(percent, ResistorColorCode.TolerancePercent(color));
    }

    /// <summary>
    /// The temperature coefficient colours of IEC 60062:2016 in ppm/K. White, gold and silver have none.
    /// </summary>
    [Theory]
    [InlineData(BandColor.Black, 250.0)]
    [InlineData(BandColor.Brown, 100.0)]
    [InlineData(BandColor.Red, 50.0)]
    [InlineData(BandColor.Orange, 15.0)]
    [InlineData(BandColor.Yellow, 25.0)]
    [InlineData(BandColor.Green, 20.0)]
    [InlineData(BandColor.Blue, 10.0)]
    [InlineData(BandColor.Violet, 5.0)]
    [InlineData(BandColor.Grey, 1.0)]
    [InlineData(BandColor.White, null)]
    [InlineData(BandColor.Gold, null)]
    [InlineData(BandColor.Silver, null)]
    public void EachTemperatureColourHasItsCoefficient(BandColor color, double? ppm)
    {
        Assert.Equal(ppm, ResistorColorCode.TemperatureCoefficientPpm(color));
    }

    /// <summary>
    /// Five and six bands have three digits: orange, orange, black, brown is 330 · 10 Ω = 3.3 kΩ. Coded back with three
    /// digits it gives the same bands.
    /// </summary>
    [Fact]
    public void ThreeDigitBandsGoBothWays()
    {
        Assert.Equal(3300, ResistorColorCode.Ohm([BandColor.Orange, BandColor.Orange, BandColor.Black], BandColor.Brown));

        var (digits, multiplier, shown) = ResistorColorCode.Encode(3300, 3);
        Assert.Equal([BandColor.Orange, BandColor.Orange, BandColor.Black], digits);
        Assert.Equal(BandColor.Brown, multiplier);
        Assert.Equal(3300, shown);
    }

    [Fact]
    public void AllBlackDigitsGiveZero()
    {
        Assert.Equal(0, ResistorColorCode.Ohm([BandColor.Black, BandColor.Black], BandColor.Red));
    }

    /// <summary>
    /// Two digit bands show 10 · 10⁻² = 0.1 Ω to 99 · 10⁹ Ω. Three show 100 · 10⁻² = 1 Ω to 999 · 10⁹ Ω.
    /// </summary>
    [Theory]
    [InlineData(0.1, 2, 0.1)]
    [InlineData(99e9, 2, 99e9)]
    [InlineData(1, 3, 1)]
    [InlineData(999e9, 3, 999e9)]
    public void TheEndsOfTheColourCodeCanBeShown(double ohm, int significantDigits, double shown)
    {
        Assert.Equal(shown, ResistorColorCode.Encode(ohm, significantDigits).ShownOhm, shown * 1e-12);
    }

    /// <summary>
    /// 0.09 Ω needs 9 · 10⁻² with one digit or 90 · 10⁻³, which has no colour. 100 GΩ needs 10 · 10¹⁰. 99.5 GΩ rounds
    /// up to 100 GΩ with two digits and so leaves the range too. 0.99 Ω with three digits needs 990 · 10⁻³.
    /// </summary>
    [Theory]
    [InlineData(0.09, 2)]
    [InlineData(100e9, 2)]
    [InlineData(99.5e9, 2)]
    [InlineData(0.99, 3)]
    [InlineData(1e12, 3)]
    public void AValueOutsideTheColourCodeIsRejected(double ohm, int significantDigits)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => ResistorColorCode.Encode(ohm, significantDigits));
    }

    /// <summary>
    /// A half rounds up as on paper: 46.5 Ω with two digits is 47 Ω, yellow, violet, black.
    /// </summary>
    [Fact]
    public void AHalfRoundsUp()
    {
        var (digits, multiplier, shown) = ResistorColorCode.Encode(46.5, 2);

        Assert.Equal([BandColor.Yellow, BandColor.Violet], digits);
        Assert.Equal(BandColor.Black, multiplier);
        Assert.Equal(47, shown);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(4)]
    public void OnlyTwoOrThreeDigitBandsExist(int significantDigits)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => ResistorColorCode.Encode(4700, significantDigits));
    }

    [Fact]
    public void AZeroValueHasNoBands()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => ResistorColorCode.Encode(0, 2));
    }

    // Thermal path

    /// <summary>
    /// Without a heat sink, R_thJA goes in as R_thJC and the other two are 0. 1 W with 62 K/W at 25 °C gives 87 °C.
    /// The case and the sink then show the ambient, because they have no resistance to it.
    /// </summary>
    [Fact]
    public void WithoutAHeatSinkTheWholePathIsJunctionToAmbient()
    {
        var path = new ThermalPath(62, 0, 0);

        Assert.Equal(87, path.JunctionCelsius(1, 25), 1e-12);
        Assert.Equal(25, path.CaseCelsius(1, 25), 1e-12);
        Assert.Equal(25, path.SinkCelsius(1, 25), 1e-12);
        Assert.Equal(150.0 / 62, path.MaximumPowerWatt(175, 25), 1e-12);
    }

    /// <summary>
    /// A heat sink with exactly the required resistance brings the junction exactly to its limit:
    /// (150 − 40) / 20 − 1 − 0.5 = 4 K/W, and 40 + 20 · 5.5 = 150 °C.
    /// </summary>
    [Fact]
    public void TheRequiredSinkBringsTheJunctionToItsLimit()
    {
        double sink = ThermalPath.RequiredSinkKelvinPerWatt(20, 150, 40, 1, 0.5);

        Assert.Equal(4, sink, 1e-12);
        Assert.Equal(150, new ThermalPath(1, 0.5, sink).JunctionCelsius(20, 40), 1e-12);
    }

    /// <summary>
    /// 100 W through 1.15 + 0.5 K/W already rises 165 K, more than the 110 K from 40 °C to 150 °C.
    /// So the sink would need 110/100 − 1.65 = −0.55 K/W, which does not exist.
    /// </summary>
    [Fact]
    public void TooMuchPowerNeedsANegativeSink()
    {
        Assert.Equal(-0.55, ThermalPath.RequiredSinkKelvinPerWatt(100, 150, 40, 1.15, 0.5), 1e-12);
    }

    [Fact]
    public void AnAmbientAtTheLimitAllowsNoPower()
    {
        var path = new ThermalPath(1, 0.5, 4);

        Assert.Equal(0, path.MaximumPowerWatt(150, 150));
        Assert.True(path.MaximumPowerWatt(150, 160) < 0);
    }

    [Fact]
    public void InvalidThermalInputsAreRejected()
    {
        Assert.Throws<ArgumentException>(() => new ThermalPath(0, 0, 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => new ThermalPath(-1, 0.5, 4));
        Assert.Throws<ArgumentOutOfRangeException>(() => new ThermalPath(1, -0.5, 4));
        Assert.Throws<ArgumentOutOfRangeException>(() => new ThermalPath(1, 0.5, -4));
        Assert.Throws<ArgumentOutOfRangeException>(() => ThermalPath.RequiredSinkKelvinPerWatt(0, 150, 40, 1, 0.5));
        Assert.Throws<ArgumentOutOfRangeException>(() => ThermalPath.RequiredSinkKelvinPerWatt(10, double.NaN, 40, 1, 0.5));
    }
}

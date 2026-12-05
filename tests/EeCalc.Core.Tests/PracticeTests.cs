using EeCalc.Core;

namespace EeCalc.Core.Tests;

public class PracticeTests
{
    [Fact]
    public void ACopperConductorStaysBelowTheLimitOfIec60228()
    {
        // IEC 60228, Table 1: a 1.5 mm² class 1 plain copper conductor has at most 12.1 Ω/km at 20 °C.
        // With 1/58 Ω·mm²/m, the nominal value is 11.49 Ω/km.
        double ohm = ConductorResistance.Ohm(ConductorMaterial.Copper, 1000, 1.5, 20);

        Assert.Equal(1000 / (58 * 1.5), ohm, 1e-9);
        Assert.InRange(ohm, 11, 12.1);
    }

    [Fact]
    public void CopperGainsAboutFourPercentPerTenKelvin()
    {
        // IEC 60028: α₂₀ = 0.00393 1/K, so 10 K above 20 °C give 1 + 0.0393.
        double cold = ConductorResistance.Ohm(ConductorMaterial.Copper, 1, 1, 20);
        double hot = ConductorResistance.Ohm(ConductorMaterial.Copper, 1, 1, 30);

        Assert.Equal(1.0393, hot / cold, 1e-9);
    }

    [Fact]
    public void TheResistanceMethodAgreesWithIec60076()
    {
        // IEC 60076-2: θ₂ = R₂/R₁ · (235 + θ₁) − 235 for copper. 1 Ω at 20 °C and 1.2 Ω hot give 71.0 °C.
        // The material gives 234.45 instead of 235, which differs by less than 0.2 K here.
        double expected = 1.2 * (235 + 20) - 235;
        double temperature = ConductorResistance.TemperatureFromResistance(ConductorMaterial.Copper, 1, 20, 1.2);

        Assert.Equal(expected, temperature, 0.2);
    }

    [Fact]
    public void TheThreePhaseDropFollowsAnnexGOfIec60364()
    {
        // IEC 60364-5-52, Annex G: u = b·(ρ₁·L/S·cos φ + λ·L·sin φ)·I_B, b = 1 for three-phase, Δu = u/U₀
        // with U₀ = 230.9 V line to neutral, ρ₁ = 0.0225 Ω·mm²/m for copper and λ = 0.08 mΩ/m.
        // 100 A, cos φ = 0.8, 50 m of 35 mm²: u = (0.0225·50/35·0.8 + 0.00008·50·0.6)·100 = 2.811 V, 1.217 %.
        double phaseVolt = 400 / Math.Sqrt(3);
        double annexG = (0.0225 * 50 / 35 * 0.8 + 0.00008 * 50 * 0.6) * 100;
        var drop = new VoltageDrop(SupplySystem.ThreePhase, 400, 100, 0.8, 50, 35, 0.0225, 0.00008);

        Assert.Equal(annexG / phaseVolt * 100, drop.DropPercent, 1e-9);
        Assert.Equal(1.2174, drop.DropPercent, 1e-4);
    }

    [Fact]
    public void TheSinglePhaseDropCountsBothConductors()
    {
        // Annex G with b = 2: 16 A, cos φ = 1, 20 m of 1.5 mm²: u = 2·0.0225·20/1.5·16 = 9.6 V, 4.17 % of 230 V.
        var drop = new VoltageDrop(SupplySystem.SinglePhase, 230, 16, 1, 20, 1.5, 0.0225, 0.00008);

        Assert.Equal(9.6, drop.DropVolt, 1e-9);
        Assert.Equal(2.5, drop.SmallestCrossSectionFor(3));
    }

    [Fact]
    public void TheLongestLengthGivesExactlyTheLimit()
    {
        var drop = new VoltageDrop(SupplySystem.DirectCurrent, 24, 5, 1, 10, 2.5, 0.0225, 0);
        double longest = drop.LongestLengthMeterFor(3);
        var atLimit = new VoltageDrop(SupplySystem.DirectCurrent, 24, 5, 1, longest, 2.5, 0.0225, 0);

        Assert.Equal(3, atLimit.DropPercent, 1e-9);
    }

    [Fact]
    public void TheLedResistorTakesTheRestOfTheVoltage()
    {
        // 5 V, a red LED with 2 V at 20 mA: R = 3 V / 20 mA = 150 Ω, 60 mW.
        var led = new LedResistor(5, 2, 0.02, 1);

        Assert.Equal(150, led.ExactOhm, 1e-9);
        Assert.Equal(0.06, led.ResistorPowerWatt(150), 1e-12);
        Assert.Equal(0.4, led.Efficiency, 1e-12);
        Assert.Throws<ArgumentException>(() => new LedResistor(5, 2, 0.02, 3));
    }

    [Fact]
    public void TheJunctionTemperatureAddsAllDrops()
    {
        // 10 W through 1.5 + 0.5 + 3 K/W at 40 °C: 40 + 10·5 = 90 °C.
        var path = new ThermalPath(1.5, 0.5, 3);

        Assert.Equal(90, path.JunctionCelsius(10, 40), 1e-12);
        Assert.Equal(75, path.CaseCelsius(10, 40), 1e-12);
        Assert.Equal(17, path.MaximumPowerWatt(125, 40), 1e-12);
        Assert.Equal(6.5, ThermalPath.RequiredSinkKelvinPerWatt(10, 125, 40, 1.5, 0.5), 1e-12);
    }

    /// <summary>
    /// 30 m of 3 × 1.5 mm² Cu at 80 °C behind Z_e = 0.3 Ω: ρ = (1/58)·(1 + 0.00393·60) = 0.0213069 Ω·mm²/m,
    /// R_L = R_PE = 0.426138 Ω, Z_s = 1.152276 Ω, I_k1 = 0.95 · 230 V / Z_s = 189.625 A.
    /// B16 needs I_a = 5 · 16 A = 80 A: l_max = (218.5 V / 80 A − 0.3 Ω) / 0.0284092 Ω/m = 85.580 m. C16 gives 37.510 m.
    /// </summary>
    [Fact]
    public void TheFaultLoopGivesTheFaultCurrentAndTheLongestCable()
    {
        var loop = new FaultLoop(230, 0.3, ConductorMaterial.Copper, 30, 1.5, 1.5, 80);

        Assert.Equal(1.152276, loop.LoopOhm, 1e-5);
        Assert.Equal(189.625, loop.FaultAmpere, 1e-2);
        Assert.Equal(80, FaultLoop.TripAmpere(BreakerCurve.B, 16), 1e-12);
        Assert.Equal(85.580, loop.MaximumLengthMeter(FaultLoop.TripAmpere(BreakerCurve.B, 16)), 1e-2);
        Assert.Equal(37.510, loop.MaximumLengthMeter(FaultLoop.TripAmpere(BreakerCurve.C, 16)), 1e-2);
        Assert.Equal(0, loop.MaximumLengthMeter(FaultLoop.TripAmpere(BreakerCurve.D, 63)), 1e-12);
    }

    /// <summary>
    /// 11 kW, 400 V, η = 0.9, cos φ = 0.85: P₁ = 12.222 kW, S = 14.379 kVA, I = S / (√3 · 400 V) = 20.754 A.
    /// At 1460 1/min: M = 11 kW / (2π · 1460/60 1/s) = 71.947 N·m, four poles with n_s = 1500 1/min.
    /// </summary>
    [Fact]
    public void TheNameplateGivesTheMotorCurrent()
    {
        var motor = new Motor(PhaseSystem.ThreePhase, 11e3, 400, 0.9, 0.85);

        Assert.Equal(12222.22, motor.InputWatt, 1e-2);
        Assert.Equal(20.7544, motor.RatedAmpere, 1e-3);
        Assert.Equal(7574.66, motor.ReactiveVar, 1e-1);
        Assert.Equal(71.9469, Motor.TorqueNewtonMeter(11e3, 1460), 1e-3);
        Assert.Equal(1500, Motor.SynchronousSpeedPerMinute(1460, 50));
        Assert.Equal(3000, Motor.SynchronousSpeedPerMinute(2900, 50));
        Assert.Equal(1000, Motor.SynchronousSpeedPerMinute(960, 50));
        // A speed equal to a synchronous speed is that speed with no slip, not the next higher one.
        Assert.Equal(1500, Motor.SynchronousSpeedPerMinute(1500, 50));
        Assert.Equal(3000, Motor.SynchronousSpeedPerMinute(3000, 50));
        Assert.Equal(1800, Motor.SynchronousSpeedPerMinute(1750, 60));
        Assert.Null(Motor.SynchronousSpeedPerMinute(3100, 50));
    }

    /// <summary>
    /// Bridge on 12 V, 50 Hz, U_F = 0.7 V, 1 A, 4.7 mF: Û = 16.9706 − 1.4 = 15.5706 V, ΔU = 1 A / (100 Hz · 4.7 mF) = 2.1277 V,
    /// mean 14.5067 V. For 1 V ripple, C = 1 A / (100 Hz · 1 V) = 10 mF. A half-wave rectifier has half the ripple frequency.
    /// </summary>
    [Fact]
    public void TheSmoothingCapacitorGivesTheRipple()
    {
        var bridge = new Rectifier(RectifierCircuit.Bridge, 12, 50, 0.7, 1);
        var halfWave = new Rectifier(RectifierCircuit.HalfWave, 12, 50, 0.7, 1);

        Assert.Equal(15.5706, bridge.PeakVolt, 1e-4);
        Assert.Equal(2.12766, bridge.RippleVolt(4.7e-3), 1e-5);
        Assert.Equal(14.5067, bridge.MeanVolt(4.7e-3), 1e-4);
        Assert.Equal(10e-3, bridge.CapacitanceFor(1), 1e-12);
        Assert.Equal(16.9706, bridge.ReverseVolt, 1e-4);
        Assert.Equal(4.25532, halfWave.RippleVolt(4.7e-3), 1e-5);
        Assert.Equal(33.9411, halfWave.ReverseVolt, 1e-4);
    }

    /// <summary>
    /// 4s2p of 3.6 V, 3 Ah cells: 14.4 V, 6 Ah, 86.4 Wh. With 80 % usable and 20 W: 69.12 Wh / 20 W = 3.456 h.
    /// Behind a converter with η = 0.9: 3.1104 h. At 2 A: 4.8 Ah / 2 A = 2.4 h at 0.333 C.
    /// </summary>
    [Fact]
    public void ThePackGivesItsEnergyAndRuntime()
    {
        var pack = new BatteryPack(3.6, 3, 4, 2);

        Assert.Equal(14.4, pack.Volt, 1e-12);
        Assert.Equal(86.4, pack.WattHour, 1e-12);
        Assert.Equal(3.456, pack.RuntimeHourAtPower(20, 0.8, 1), 1e-12);
        Assert.Equal(3.1104, pack.RuntimeHourAtPower(20, 0.8, 0.9), 1e-12);
        Assert.Equal(2.4, pack.RuntimeHourAtCurrent(2, 0.8), 1e-12);
        Assert.Equal(1.0 / 3, pack.CRate(2), 1e-12);
        Assert.Equal(3.2, pack.ChargeHour(1.5, 0.8), 1e-12);
    }

    /// <summary>
    /// ASTM B258 tables: 10 AWG is 2.588 mm and 5.261 mm², 4/0 AWG is 0.46 in = 11.684 mm and 107.2 mm².
    /// 2.5 mm² lies between 14 AWG (2.08 mm²) and 13 AWG (2.62 mm²), nearer to 13.
    /// </summary>
    [Fact]
    public void TheWireGaugeMatchesTheTable()
    {
        Assert.Equal(2.5882, WireGauge.DiameterMillimeter(10), 1e-4);
        Assert.Equal(5.2611, WireGauge.CrossSectionSquareMillimeter(10), 1e-3);
        Assert.Equal(11.684, WireGauge.DiameterMillimeter(-3), 1e-9);
        Assert.Equal(13, WireGauge.Nearest(2.5));
        Assert.Equal(13, WireGauge.AtLeast(2.5));
        Assert.Equal(10, WireGauge.AtLeast(WireGauge.CrossSectionSquareMillimeter(10)));
        Assert.Null(WireGauge.AtLeast(120));
        Assert.Equal("4/0", WireGauge.Name(-3));
        Assert.True(WireGauge.TryParse("0000", out int gauge) && gauge == -3);
        Assert.True(WireGauge.TryParse("2/0", out gauge) && gauge == -1);
        Assert.False(WireGauge.TryParse("41", out _));
    }

    /// <summary>
    /// IEC 60062: brown, black, red is 10 · 10² Ω. Yellow, violet, black, brown is 470 · 10 Ω. Yellow, violet, gold is 4.7 Ω.
    /// </summary>
    [Fact]
    public void TheColourCodeGoesBothWays()
    {
        Assert.Equal(1000, ResistorColorCode.Ohm([BandColor.Brown, BandColor.Black], BandColor.Red));
        Assert.Equal(4700, ResistorColorCode.Ohm([BandColor.Yellow, BandColor.Violet, BandColor.Black], BandColor.Brown));
        Assert.Equal(4.7, ResistorColorCode.Ohm([BandColor.Yellow, BandColor.Violet], BandColor.Gold));

        var (digits, multiplier, shown) = ResistorColorCode.Encode(0.47, 2);
        Assert.Equal([BandColor.Yellow, BandColor.Violet], digits);
        Assert.Equal(BandColor.Silver, multiplier);
        Assert.Equal(0.47, shown);

        // 1234 Ω has more digits than two bands can show, so the bands give 1.2 kΩ.
        Assert.Equal(1200, ResistorColorCode.Encode(1234, 2).ShownOhm);
        // 9.96 Ω rounds up to 10 Ω, one digit more, so the multiplier moves up.
        Assert.Equal([BandColor.Brown, BandColor.Black], ResistorColorCode.Encode(9.96, 2).Digits);
        Assert.Equal(BandColor.Black, ResistorColorCode.Encode(9.96, 2).Multiplier);
        Assert.Throws<ArgumentOutOfRangeException>(() => ResistorColorCode.Encode(0.047, 2));
        // IEC 60062:2016: gold ±5 %, grey ±0.01 %. Black has no tolerance and stands for 250 ppm/K.
        Assert.Equal(5, ResistorColorCode.TolerancePercent(BandColor.Gold));
        Assert.Equal(0.01, ResistorColorCode.TolerancePercent(BandColor.Grey));
        Assert.Null(ResistorColorCode.TolerancePercent(BandColor.Black));
        Assert.Equal(250, ResistorColorCode.TemperatureCoefficientPpm(BandColor.Black));
        Assert.Null(ResistorColorCode.TemperatureCoefficientPpm(BandColor.White));
    }

    /// <summary>
    /// IEC 60028 defines annealed copper with 1/58 Ω·mm²/m and 0.00393 1/K at 20 °C. IEC 60889 gives hard-drawn
    /// aluminium wire 0.028264 Ω·mm²/m and 0.00403 1/K at 20 °C.
    /// </summary>
    [Fact]
    public void TheMaterialsHaveTheConstantsOfIec60028AndIec60889()
    {
        Assert.Equal(0.0172414, ConductorMaterial.Copper.ResistivityOhmSquareMillimeterPerMeter, 1e-7);
        Assert.Equal(0.00393, ConductorMaterial.Copper.TemperatureCoefficientPerKelvin, 1e-12);
        Assert.Equal(0.028264, ConductorMaterial.Aluminium.ResistivityOhmSquareMillimeterPerMeter, 1e-12);
        Assert.Equal(0.00403, ConductorMaterial.Aluminium.TemperatureCoefficientPerKelvin, 1e-12);
    }

    /// <summary>
    /// IEC 60228, class 2 stranded plain copper: the largest resistance at 20 °C in Ω/km. The nominal value 1/(58·A)
    /// stays below every limit. The limit lies up to 12.2 % above it, at 50 mm² with 0.387 Ω/km against 0.3448 Ω/km.
    /// </summary>
    [Theory]
    [InlineData(1.5, 12.1)]
    [InlineData(2.5, 7.41)]
    [InlineData(4, 4.61)]
    [InlineData(6, 3.08)]
    [InlineData(10, 1.83)]
    [InlineData(16, 1.15)]
    [InlineData(25, 0.727)]
    [InlineData(35, 0.524)]
    [InlineData(50, 0.387)]
    [InlineData(95, 0.193)]
    [InlineData(240, 0.0754)]
    public void AStrandedCopperConductorStaysBelowTheLimitOfIec60228(double squareMillimeter, double limitOhmPerKilometer)
    {
        double ohm = ConductorResistance.Ohm(ConductorMaterial.Copper, 1000, squareMillimeter, 20);

        Assert.InRange(ohm, limitOhmPerKilometer / 1.125, limitOhmPerKilometer);
    }

    /// <summary>
    /// IEC 60228, class 5 flexible plain copper: the largest resistance at 20 °C in Ω/km. The limit lies up to 15.7 %
    /// above the nominal value, at 1.5 mm² with 13.3 Ω/km against 11.49 Ω/km.
    /// </summary>
    [Theory]
    [InlineData(1.5, 13.3)]
    [InlineData(2.5, 7.98)]
    [InlineData(4, 4.95)]
    [InlineData(6, 3.30)]
    [InlineData(10, 1.91)]
    public void AFlexibleCopperConductorStaysBelowTheLimitOfIec60228(double squareMillimeter, double limitOhmPerKilometer)
    {
        double ohm = ConductorResistance.Ohm(ConductorMaterial.Copper, 1000, squareMillimeter, 20);

        Assert.InRange(ohm, limitOhmPerKilometer / 1.16, limitOhmPerKilometer);
    }

    /// <summary>
    /// IEC 60228, class 2 stranded aluminium: the largest resistance at 20 °C in Ω/km. The limit lies up to 13.4 %
    /// above the nominal value 0.028264/A, at 50 mm² with 0.641 Ω/km against 0.5653 Ω/km.
    /// </summary>
    [Theory]
    [InlineData(16, 1.91)]
    [InlineData(25, 1.20)]
    [InlineData(35, 0.868)]
    [InlineData(50, 0.641)]
    [InlineData(70, 0.443)]
    [InlineData(95, 0.320)]
    [InlineData(120, 0.253)]
    [InlineData(150, 0.206)]
    [InlineData(185, 0.164)]
    [InlineData(240, 0.125)]
    public void AStrandedAluminiumConductorStaysBelowTheLimitOfIec60228(double squareMillimeter, double limitOhmPerKilometer)
    {
        double ohm = ConductorResistance.Ohm(ConductorMaterial.Aluminium, 1000, squareMillimeter, 20);

        Assert.InRange(ohm, limitOhmPerKilometer / 1.14, limitOhmPerKilometer);
    }

    /// <summary>
    /// IEC 60228 corrects a resistance measured at t to 20 °C with 254.5/(234.5 + t) for copper and 248/(228 + t) for
    /// aluminium. So R_t/R₂₀ is (234.5 + t)/254.5 or (228 + t)/248. At 90 °C this is 1.27505 for copper, and the linear
    /// model gives 1 + 0.00393 · 70 = 1.2751. For aluminium it is 1.28226 against 1 + 0.00403 · 70 = 1.2821.
    /// </summary>
    [Theory]
    [InlineData("Copper", 5)]
    [InlineData("Copper", 70)]
    [InlineData("Copper", 90)]
    [InlineData("Aluminium", 5)]
    [InlineData("Aluminium", 70)]
    [InlineData("Aluminium", 90)]
    public void TheTemperatureFactorMatchesTheCorrectionOfIec60228(string materialName, double celsius)
    {
        bool copper = materialName == "Copper";
        ConductorMaterial material = copper ? ConductorMaterial.Copper : ConductorMaterial.Aluminium;
        double expected = copper ? (234.5 + celsius) / 254.5 : (228 + celsius) / 248;

        double factor = ConductorResistance.Ohm(material, 1, 1, celsius) / ConductorResistance.Ohm(material, 1, 1, 20);

        Assert.Equal(expected, factor, expected * 2e-4);
    }

    /// <summary>
    /// ASTM B258 lists the diameters in mils, rounded to four significant digits. 36 AWG is 5 mil = 0.127 mm, so the
    /// formula gives 5 mil · 92^((36 − n)/39), for example 80.81 mil for 12 AWG and 409.64 mil for 3/0 AWG.
    /// </summary>
    [Theory]
    [InlineData(-3, 460.0)]
    [InlineData(-2, 409.6)]
    [InlineData(-1, 364.8)]
    [InlineData(0, 324.9)]
    [InlineData(10, 101.9)]
    [InlineData(12, 80.8)]
    [InlineData(14, 64.1)]
    [InlineData(18, 40.3)]
    [InlineData(24, 20.1)]
    [InlineData(36, 5.0)]
    public void TheGaugeDiameterMatchesTheTableOfAstmB258(int gauge, double mil)
    {
        Assert.Equal(mil, WireGauge.DiameterMillimeter(gauge) / 0.0254, 0.05);
    }

    /// <summary>
    /// Worked by hand: a circular mil is the area of a circle with 1 mil diameter. 4/0 AWG has 460 mil, so its area is
    /// 460² = 211600 cmil = 211.6 kcmil, and 1 kcmil = π/4 · 0.0254² mm² · 1000 = 0.5067 mm².
    /// </summary>
    [Fact]
    public void FourOughtGaugeHas211Point6Kcmil()
    {
        double kcmilSquareMillimeter = Math.PI / 4 * 0.0254 * 0.0254 * 1000;

        Assert.Equal(211.6, WireGauge.CrossSectionSquareMillimeter(-3) / kcmilSquareMillimeter, 1e-9);
        Assert.Equal(0.50671, kcmilSquareMillimeter, 1e-5);
    }

    /// <summary>
    /// IEC 60364-5-52, Annex G with ρ₁ = 0.036 Ω·mm²/m for aluminium, λ = 0.08 mΩ/m and b = 2, worked by hand:
    /// 10 A, cos φ = 0.9, sin φ = 0.43589, 100 m of 16 mm². u = 2 · (0.036 · 100/16 · 0.9 + 0.00008 · 100 · 0.43589) · 10
    /// = 2 · (0.2025 + 0.0034871) · 10 = 4.11974 V, which is 1.79119 % of 230 V.
    /// </summary>
    [Fact]
    public void TheSinglePhaseDropOfAluminiumFollowsAnnexG()
    {
        var drop = new VoltageDrop(SupplySystem.SinglePhase, 230, 10, 0.9, 100, 16, 0.036, 0.00008);

        Assert.Equal(4.11974, drop.DropVolt, 1e-5);
        Assert.Equal(1.79119, drop.DropPercent, 1e-5);
    }

    /// <summary>
    /// IEC 60898-1: the instantaneous release of a B, C or D breaker lies between 3 and 5, 5 and 10 or 10 and 20 times
    /// I_n. The card takes the upper limit, at which the breaker surely trips. So a 16 A breaker needs 80, 160 or 320 A.
    /// </summary>
    [Theory]
    [InlineData(BreakerCurve.B, 5, 80)]
    [InlineData(BreakerCurve.C, 10, 160)]
    [InlineData(BreakerCurve.D, 20, 320)]
    public void TheTripCurrentIsTheUpperLimitOfIec60898(BreakerCurve curve, double multiple, double ampere)
    {
        Assert.Equal(multiple, FaultLoop.TripMultiple(curve));
        Assert.Equal(ampere, FaultLoop.TripAmpere(curve, 16), 1e-12);
    }

    /// <summary>
    /// International Rectifier (Infineon) IRF540N datasheet: R_θJC = 1.15 °C/W, T_J,max = 175 °C, P_D = 130 W at
    /// T_C = 25 °C and a linear derating of 0.87 W/°C. Worked by hand: (175 − 25) K / 1.15 K/W = 130.4 W, 1/1.15 = 0.8696.
    /// </summary>
    [Fact]
    public void TheDatasheetPowerFollowsFromTheJunctionToCaseResistance()
    {
        var path = new ThermalPath(1.15, 0, 0);

        Assert.Equal(130, path.MaximumPowerWatt(175, 25), 0.5);
        Assert.Equal(0.87, 1 / path.TotalKelvinPerWatt, 5e-3);
    }

    /// <summary>
    /// IEC 60063: the E6, E12 and E24 values of one decade.
    /// </summary>
    [Fact]
    public void TheSeriesHoldTheValuesOfIec60063()
    {
        Assert.Equal([1.0, 1.5, 2.2, 3.3, 4.7, 6.8], Rounded(StandardValue.Between(1, 9.9, ESeries.E6)));
        Assert.Equal([1.0, 1.2, 1.5, 1.8, 2.2, 2.7, 3.3, 3.9, 4.7, 5.6, 6.8, 8.2], Rounded(StandardValue.Between(1, 9.9, ESeries.E12)));
        Assert.Equal(
            [1.0, 1.1, 1.2, 1.3, 1.5, 1.6, 1.8, 2.0, 2.2, 2.4, 2.7, 3.0, 3.3, 3.6, 3.9, 4.3, 4.7, 5.1, 5.6, 6.2, 6.8, 7.5, 8.2, 9.1],
            Rounded(StandardValue.Between(1, 9.9, ESeries.E24)));
        Assert.Equal(96, StandardValue.Between(1, 9.99, ESeries.E96).Count);
    }

    private static IEnumerable<double> Rounded(IReadOnlyList<double> values) => values.Select(value => Math.Round(value, 6));
}

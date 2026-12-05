using EeCalc.Core;

namespace EeCalc.Core.Tests;

/// <summary>
/// Every select option of the DC cards at the core level: the six input pairs of Ohm's law, the three kinds of parts
/// in series and in parallel, the divider with and without load, every E series of the divider design and the three
/// ways to give a Thévenin source. Edge cases check zero, extreme values, the switch points and the exceptions.
/// </summary>
public class DcOptionTests
{
    private static void AssertRelative(double expected, double actual, double tolerance = 1e-12)
    {
        Assert.Equal(expected, actual, Math.Abs(expected) * tolerance);
    }

    // Ohm's law

    [Theory]
    [InlineData(OhmsLawInputs.VoltageCurrent, 230, 100.0 / 23)]
    [InlineData(OhmsLawInputs.VoltageResistance, 230, 52.9)]
    [InlineData(OhmsLawInputs.VoltagePower, 230, 1000)]
    [InlineData(OhmsLawInputs.CurrentResistance, 100.0 / 23, 52.9)]
    [InlineData(OhmsLawInputs.CurrentPower, 100.0 / 23, 1000)]
    [InlineData(OhmsLawInputs.ResistancePower, 52.9, 1000)]
    public void EveryPairOfInputsGivesTheSameKettle(OhmsLawInputs inputs, double first, double second)
    {
        // 1000 W at 230 V: I = 1000/230 = 4.34783 A, R = 230²/1000 = 52.9 Ω, G = 1/52.9 Ω = 18.9036 mS.
        OhmsLawResult result = OhmsLaw.Solve(inputs, first, second);

        AssertRelative(230, result.VoltageVolt);
        AssertRelative(100.0 / 23, result.CurrentAmpere);
        AssertRelative(52.9, result.ResistanceOhm);
        AssertRelative(1000, result.PowerWatt);
        AssertRelative(1 / 52.9, result.ConductanceSiemens);
    }

    [Fact]
    public void TinyAndHugeInputsStayExact()
    {
        // 1 µV and 1 nA: R = 1 kΩ, P = 1e-15 W. 1 MV and 1 kA: R = 1 kΩ, P = 1 GW.
        OhmsLawResult tiny = OhmsLaw.Solve(OhmsLawInputs.VoltageCurrent, 1e-6, 1e-9);
        OhmsLawResult huge = OhmsLaw.Solve(OhmsLawInputs.VoltageCurrent, 1e6, 1e3);

        AssertRelative(1e3, tiny.ResistanceOhm);
        AssertRelative(1e-15, tiny.PowerWatt);
        AssertRelative(1e3, huge.ResistanceOhm);
        AssertRelative(1e9, huge.PowerWatt);
    }

    [Theory]
    [InlineData(0, 1)]
    [InlineData(1, 0)]
    [InlineData(-12, 2)]
    [InlineData(12, -2)]
    [InlineData(double.NaN, 2)]
    [InlineData(12, double.PositiveInfinity)]
    public void OhmsLawRejectsInputsThatAreNotPositiveAndFinite(double first, double second)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => OhmsLaw.Solve(OhmsLawInputs.VoltageCurrent, first, second));
    }

    [Theory]
    [InlineData(1e-200, 1e-200)]
    [InlineData(1e200, 1e200)]
    public void OhmsLawRejectsResultsThatUnderflowOrOverflow(double volt, double ampere)
    {
        // P = U·I is 1e-400 W or 1e400 W, which a double holds as 0 or infinity.
        Assert.Throws<ArgumentOutOfRangeException>(() => OhmsLaw.Solve(OhmsLawInputs.VoltageCurrent, volt, ampere));
    }

    [Fact]
    public void OhmsLawRejectsAnUnknownPairOfInputs()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => OhmsLaw.Solve((OhmsLawInputs)99, 12, 2));
    }

    // Series and parallel

    [Theory]
    [InlineData(ComponentKind.Resistor)]
    [InlineData(ComponentKind.Inductor)]
    [InlineData(ComponentKind.Capacitor)]
    public void OnePartIsItsOwnTotalInSeriesAndInParallel(ComponentKind kind)
    {
        AssertRelative(47, SeriesParallel.Series(kind, [47]));
        AssertRelative(47, SeriesParallel.Parallel(kind, [47]));
    }

    [Theory]
    [InlineData(ComponentKind.Resistor, 2, 0.5)]
    [InlineData(ComponentKind.Inductor, 2, 0.5)]
    [InlineData(ComponentKind.Capacitor, 0.5, 2)]
    public void TwoEqualPartsDoubleOrHalveTheValue(ComponentKind kind, double seriesFactor, double parallelFactor)
    {
        // R and L add in series. C adds in parallel, so two equal capacitors in series give half.
        AssertRelative(seriesFactor * 10, SeriesParallel.Series(kind, [10, 10]));
        AssertRelative(parallelFactor * 10, SeriesParallel.Parallel(kind, [10, 10]));
    }

    [Theory]
    [InlineData(ComponentKind.Resistor, 2, 6)]
    [InlineData(ComponentKind.Inductor, 2, 6)]
    [InlineData(ComponentKind.Capacitor, 6, 2)]
    public void TheSeriesVoltageSplitsByTheWeightOfEachPart(ComponentKind kind, double first, double second)
    {
        // Parts of 1 and 3 on 8 V. R and L take 8 V · 1/4 and 8 V · 3/4.
        // C takes the voltage in proportion to 1/C: weights 1 and 1/3, so 8 V · 3/4 and 8 V · 1/4.
        IReadOnlyList<double> voltages = SeriesParallel.SeriesVoltages(kind, [1, 3], 8);

        AssertRelative(first, voltages[0]);
        AssertRelative(second, voltages[1]);
    }

    [Theory]
    [InlineData(ComponentKind.Resistor, 6, 2)]
    [InlineData(ComponentKind.Inductor, 6, 2)]
    [InlineData(ComponentKind.Capacitor, 2, 6)]
    public void TheParallelCurrentSplitsByTheReciprocalWeight(ComponentKind kind, double first, double second)
    {
        // Parts of 1 and 3 carrying 8 A. R and L share in proportion to 1/R: 1 and 1/3, so 6 A and 2 A.
        // C shares in proportion to C, so 2 A and 6 A.
        IReadOnlyList<double> currents = SeriesParallel.ParallelCurrents(kind, [1, 3], 8);

        AssertRelative(first, currents[0]);
        AssertRelative(second, currents[1]);
    }

    [Fact]
    public void ANegativeTotalSplitsWithItsSign()
    {
        // −12 V on 100 Ω and 300 Ω: −3 V and −9 V. No current gives no shares.
        IReadOnlyList<double> voltages = SeriesParallel.SeriesVoltages(ComponentKind.Resistor, [100, 300], -12);
        IReadOnlyList<double> currents = SeriesParallel.ParallelCurrents(ComponentKind.Resistor, [100, 300], 0);

        AssertRelative(-3, voltages[0]);
        AssertRelative(-9, voltages[1]);
        Assert.Equal(0, currents[0]);
        Assert.Equal(0, currents[1]);
    }

    [Theory]
    [InlineData(ComponentKind.Resistor, 3, 5, 2)]
    [InlineData(ComponentKind.Inductor, 3, 5, 2)]
    [InlineData(ComponentKind.Capacitor, 3, 2, 6)]
    public void TheMissingSeriesPartFillsTheGap(ComponentKind kind, double present, double target, double expected)
    {
        // R and L: 5 − 3 = 2. C: 1/C = 1/2 − 1/3 = 1/6, so 6.
        AssertRelative(expected, SeriesParallel.MissingSeriesPart(kind, [present], target)!.Value);
    }

    [Theory]
    [InlineData(ComponentKind.Resistor, 3, 2, 6)]
    [InlineData(ComponentKind.Inductor, 3, 2, 6)]
    [InlineData(ComponentKind.Capacitor, 3, 5, 2)]
    public void TheMissingParallelPartFillsTheGap(ComponentKind kind, double present, double target, double expected)
    {
        // R and L: 1/R = 1/2 − 1/3 = 1/6, so 6. C: 5 − 3 = 2.
        AssertRelative(expected, SeriesParallel.MissingParallelPart(kind, [present], target)!.Value);
    }

    [Theory]
    [InlineData(ComponentKind.Resistor, 3)]
    [InlineData(ComponentKind.Resistor, 2)]
    [InlineData(ComponentKind.Inductor, 3)]
    [InlineData(ComponentKind.Inductor, 2)]
    [InlineData(ComponentKind.Capacitor, 3)]
    [InlineData(ComponentKind.Capacitor, 4)]
    public void NoSeriesPartIsMissingAtOrBeyondTheTarget(ComponentKind kind, double target)
    {
        // A part of 3 already reaches a target of 3. A series part only raises R and L and only lowers C.
        Assert.Null(SeriesParallel.MissingSeriesPart(kind, [3], target));
    }

    [Theory]
    [InlineData(ComponentKind.Resistor, 3)]
    [InlineData(ComponentKind.Resistor, 4)]
    [InlineData(ComponentKind.Inductor, 3)]
    [InlineData(ComponentKind.Inductor, 4)]
    [InlineData(ComponentKind.Capacitor, 3)]
    [InlineData(ComponentKind.Capacitor, 2)]
    public void NoParallelPartIsMissingAtOrBeyondTheTarget(ComponentKind kind, double target)
    {
        // A parallel part only lowers R and L and only raises C.
        Assert.Null(SeriesParallel.MissingParallelPart(kind, [3], target));
    }

    [Theory]
    [InlineData(ComponentKind.Resistor)]
    [InlineData(ComponentKind.Inductor)]
    [InlineData(ComponentKind.Capacitor)]
    public void NoPartsHaveNoTotal(ComponentKind kind)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => SeriesParallel.Series(kind, []));
        Assert.Throws<ArgumentOutOfRangeException>(() => SeriesParallel.Parallel(kind, []));
    }

    [Theory]
    [InlineData(ComponentKind.Resistor, 0)]
    [InlineData(ComponentKind.Inductor, -1)]
    [InlineData(ComponentKind.Capacitor, 0)]
    [InlineData(ComponentKind.Capacitor, double.NaN)]
    public void APartThatIsNotPositiveIsRejected(ComponentKind kind, double part)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => SeriesParallel.Series(kind, [100, part]));
        Assert.Throws<ArgumentOutOfRangeException>(() => SeriesParallel.Parallel(kind, [100, part]));
        Assert.Throws<ArgumentOutOfRangeException>(() => SeriesParallel.MissingSeriesPart(kind, [100], part));
    }

    [Fact]
    public void AnUnknownKindOfPartIsRejected()
    {
        // Before, an undefined kind was combined like a resistor without a word.
        var unknown = (ComponentKind)99;

        Assert.Throws<ArgumentOutOfRangeException>(() => SeriesParallel.Series(unknown, [100, 200]));
        Assert.Throws<ArgumentOutOfRangeException>(() => SeriesParallel.Parallel(unknown, [100, 200]));
        Assert.Throws<ArgumentOutOfRangeException>(() => SeriesParallel.SeriesVoltages(unknown, [100, 200], 12));
        Assert.Throws<ArgumentOutOfRangeException>(() => SeriesParallel.MissingParallelPart(unknown, [100], 50));
    }

    [Fact]
    public void ATotalThatIsNotFiniteIsRejected()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => SeriesParallel.SeriesVoltages(ComponentKind.Resistor, [100], double.NaN));
        Assert.Throws<ArgumentOutOfRangeException>(() => SeriesParallel.ParallelCurrents(ComponentKind.Resistor, [100], double.PositiveInfinity));
    }

    [Fact]
    public void ExtremePartsAreDominatedByTheSmallerOrLargerOne()
    {
        // 1 TΩ ∥ 1 mΩ = 1 mΩ · (1 − 1e-15). 1 pF in series with 1 F gives 1 pF · (1 − 1e-12).
        AssertRelative(1e-3, SeriesParallel.Parallel(ComponentKind.Resistor, [1e12, 1e-3]), 1e-12);
        AssertRelative(1e-12, SeriesParallel.Series(ComponentKind.Capacitor, [1e-12, 1]), 1e-11);
    }

    [Fact]
    public void ATotalThatOverflowsIsRejected()
    {
        // 1e308 Ω + 1e308 Ω exceeds the largest double, about 1.8e308.
        Assert.Throws<ArgumentOutOfRangeException>(() => SeriesParallel.Series(ComponentKind.Resistor, [1e308, 1e308]));
    }

    // Voltage divider

    [Fact]
    public void WithoutLoadTheDividerIsTheRatioOfItsResistors()
    {
        // 12 V on 10 kΩ over 4.7 kΩ: U_out = 12 V · 4.7/14.7 = 3.83673 V, I = 12 V / 14.7 kΩ = 816.327 µA.
        // P(R1) = (12 V · 10/14.7)² / 10 kΩ = 6.66389 mW, P(R2) = (3.83673 V)² / 4.7 kΩ = 3.13203 mW.
        var divider = new VoltageDivider(12, 10e3, 4.7e3);

        Assert.Null(divider.LoadOhm);
        AssertRelative(4.7e3, divider.LowerWithLoadOhm);
        AssertRelative(3.8367346938775517, divider.OutputVolt);
        AssertRelative(divider.UnloadedOutputVolt, divider.OutputVolt);
        AssertRelative(0.00081632653061224493, divider.InputCurrentAmpere);
        AssertRelative(0.0066638900458142443, divider.UpperPowerWatt, 1e-9);
        AssertRelative(0.0031320283215326957, divider.LowerPowerWatt, 1e-9);
        Assert.Equal(0, divider.LoadDeviationPercent, 1e-12);
    }

    [Fact]
    public void TheLoadDeviationIsTheShareOfTheSourceResistance()
    {
        // The divider is U₀ behind R_i = R1 ∥ R2, so U_out / U₀ − 1 = −R_i / (R_i + R_L).
        // R_i = 3197.28 Ω and R_L = 1 MΩ give −3197.28 / 1003197.28 = −0.318709 %.
        var divider = new VoltageDivider(12, 10e3, 4.7e3, 1e6);

        AssertRelative(-0.31870888994371738, divider.LoadDeviationPercent, 1e-9);
    }

    [Fact]
    public void AVeryLargeLoadLeavesTheOutputAndAVerySmallLoadShortsIt()
    {
        // R_L = 1 TΩ changes U_out by −R_i/R_L = −3.2e-9. R_L = 1 mΩ gives U₀ · R_L / (R_i + R_L) = 1.2e-6 V.
        var open = new VoltageDivider(12, 10e3, 4.7e3, 1e12);
        var shorted = new VoltageDivider(12, 10e3, 4.7e3, 1e-3);

        AssertRelative(3.8367346938775517, open.OutputVolt, 1e-8);
        AssertRelative(3.8367346938775517 * 1e-3 / (3197.278911564626 + 1e-3), shorted.OutputVolt, 1e-9);
        AssertRelative(12 / 10e3, shorted.InputCurrentAmpere, 1e-6);
    }

    [Fact]
    public void ANegativeInputGivesANegativeOutput()
    {
        // The divider is linear, so −12 V gives −3.83673 V and the same power as +12 V.
        var positive = new VoltageDivider(12, 10e3, 4.7e3, 4.7e3);
        var negative = new VoltageDivider(-12, 10e3, 4.7e3, 4.7e3);

        AssertRelative(-positive.OutputVolt, negative.OutputVolt);
        AssertRelative(positive.UpperPowerWatt, negative.UpperPowerWatt);
        AssertRelative(positive.LoadDeviationPercent, negative.LoadDeviationPercent);
    }

    [Fact]
    public void ZeroInputGivesZeroOutputAndKeepsTheRatioAndDeviation()
    {
        // The ratio and the load deviation depend only on the resistors. With R_L = 4.7 kΩ:
        // ratio = 2.35 kΩ / 12.35 kΩ = 0.190283, deviation = −3197.28 Ω / 7897.28 Ω = −40.4858 %.
        // Before, the deviation was U_out / U_out,unloaded − 1 = 0/0.
        var divider = new VoltageDivider(0, 10e3, 4.7e3, 4.7e3);

        Assert.Equal(0, divider.OutputVolt);
        Assert.Equal(0, divider.InputCurrentAmpere);
        Assert.Equal(0, divider.UpperPowerWatt);
        AssertRelative(2.35 / 12.35, divider.Ratio, 1e-12);
        AssertRelative(-3197.278911564626 / (3197.278911564626 + 4.7e3) * 100, divider.LoadDeviationPercent, 1e-12);
    }

    [Fact]
    public void ANegativeRailGivesANegativeOutputWithTheSameRatio()
    {
        // −12 V on 10 kΩ over 4.7 kΩ: U_out = −12 V · 4.7/14.7 = −3.83673 V, I_in = −816.327 µA.
        var divider = new VoltageDivider(-12, 10e3, 4.7e3);

        AssertRelative(4.7 / 14.7, divider.Ratio);
        AssertRelative(-3.8367346938775517, divider.OutputVolt);
        AssertRelative(-0.00081632653061224493, divider.InputCurrentAmpere);
        Assert.Equal(0, divider.LoadDeviationPercent);
    }

    [Theory]
    [InlineData(double.NaN, 10e3, 4.7e3, null)]
    [InlineData(double.PositiveInfinity, 10e3, 4.7e3, null)]
    [InlineData(12, 0, 4.7e3, null)]
    [InlineData(12, 10e3, -4.7e3, null)]
    [InlineData(12, 10e3, 4.7e3, 0.0)]
    [InlineData(12, 10e3, 4.7e3, double.NaN)]
    public void TheDividerRejectsInvalidValues(double inputVolt, double upperOhm, double lowerOhm, double? loadOhm)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new VoltageDivider(inputVolt, upperOhm, lowerOhm, loadOhm));
    }

    // Divider design

    [Theory]
    [InlineData(ESeries.E6, 4700)]
    [InlineData(ESeries.E12, 4700)]
    [InlineData(ESeries.E24, 5100)]
    [InlineData(ESeries.E96, 4990)]
    public void EachSeriesMeetsHalfWithTheEqualPairNearestTheTotal(ESeries series, double expected)
    {
        // Two equal values meet the ratio 0.5 exactly. The total nearest 10 kΩ on a log scale wins:
        // E6 and E12 have 4.7 (9.4 kΩ), E24 has 5.1 (10.2 kΩ) and E96 has 4.99 (9.98 kΩ).
        DividerPair pair = DividerDesign.BestPair(0.5, 10e3, series);

        AssertRelative(expected, pair.UpperOhm, 1e-9);
        AssertRelative(expected, pair.LowerOhm, 1e-9);
    }

    [Theory]
    [InlineData(ESeries.E6, 1.5, 0.001)]
    [InlineData(ESeries.E6, 1.5, 0.66)]
    [InlineData(ESeries.E6, 1.5, 0.999)]
    [InlineData(ESeries.E12, 1.25, 0.001)]
    [InlineData(ESeries.E12, 1.25, 0.66)]
    [InlineData(ESeries.E12, 1.25, 0.999)]
    [InlineData(ESeries.E24, 1.154, 0.001)]
    [InlineData(ESeries.E24, 1.154, 0.66)]
    [InlineData(ESeries.E24, 1.154, 0.999)]
    [InlineData(ESeries.E96, 1.031, 0.001)]
    [InlineData(ESeries.E96, 1.031, 0.66)]
    [InlineData(ESeries.E96, 1.031, 0.999)]
    public void TheRatioErrorStaysBelowHalfAStepOfTheSeries(ESeries series, double widestStep, double ratio)
    {
        // Rounding R1 alone to its nearest standard value changes it by at most √step − 1, and so the ratio too.
        // The widest steps are 10 to 15 in E6, 12 to 15 in E12 and 13 to 15 in E24. The widest E96 step is 133 to 137, about 3.0 %.
        DividerPair pair = DividerDesign.BestPair(ratio, 10e3, series);
        double error = Math.Abs(pair.Ratio / ratio - 1);

        Assert.True(error < Math.Sqrt(widestStep) - 1, $"Error {error} for {series}");
        Assert.InRange(pair.TotalOhm, 10e3 / Math.Sqrt(10) * (1 - 1e-9), 10e3 * Math.Sqrt(10) * (1 + 1e-9));
    }

    [Fact]
    public void APairKnowsItsRatioAndTotal()
    {
        // 3.6 kΩ over 1.8 kΩ: 1.8/5.4 = 1/3.
        var pair = new DividerPair(3600, 1800);

        AssertRelative(1.0 / 3, pair.Ratio);
        AssertRelative(5400, pair.TotalOhm);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(-0.1)]
    [InlineData(1.5)]
    [InlineData(double.NaN)]
    public void TheDesignRejectsRatiosOutsideZeroToOne(double ratio)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => DividerDesign.BestPair(ratio, 10e3, ESeries.E24));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-10e3)]
    [InlineData(double.PositiveInfinity)]
    public void TheDesignRejectsATotalThatIsNotPositive(double totalOhm)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => DividerDesign.BestPair(0.5, totalOhm, ESeries.E24));
    }

    // Thévenin and Norton source

    [Fact]
    public void AllThreeWaysGiveTheSameSource()
    {
        // The card defaults: 12 V behind 2 Ω, or 12 V and I_k = 6 A,
        // or 11.5 V at 250 mA and 10 V at 1 A: R_i = 1.5 V / 0.75 A = 2 Ω, U₀ = 11.5 V + 2 Ω · 0.25 A = 12 V.
        TheveninSource[] sources =
        [
            TheveninSource.FromVoltageAndResistance(12, 2),
            TheveninSource.FromVoltageAndCurrent(12, 6),
            TheveninSource.FromTwoLoads(11.5, 0.25, 10, 1),
        ];

        foreach (TheveninSource source in sources)
        {
            AssertRelative(12, source.OpenCircuitVolt);
            AssertRelative(2, source.InternalOhm);
            AssertRelative(6, source.ShortCircuitAmpere);
            AssertRelative(18, source.AvailablePowerWatt);
        }
    }

    [Fact]
    public void TheOrderOfTheTwoLoadPointsDoesNotMatter()
    {
        TheveninSource forward = TheveninSource.FromTwoLoads(11.5, 0.25, 10, 1);
        TheveninSource backward = TheveninSource.FromTwoLoads(10, 1, 11.5, 0.25);

        AssertRelative(forward.OpenCircuitVolt, backward.OpenCircuitVolt);
        AssertRelative(forward.InternalOhm, backward.InternalOhm);
    }

    [Fact]
    public void OpenCircuitAndShortCircuitAreValidLoadPoints()
    {
        // 12 V at 0 A is U₀ itself. 0 V at 6 A is the short circuit, so R_i = 12 V / 6 A = 2 Ω.
        TheveninSource source = TheveninSource.FromTwoLoads(12, 0, 0, 6);

        AssertRelative(12, source.OpenCircuitVolt);
        AssertRelative(2, source.InternalOhm);
    }

    [Fact]
    public void AVerySmallLoadDrawsTheShortCircuitCurrent()
    {
        // 12 V behind 2 Ω into 1 nΩ: I = 12 V / (2 Ω + 1 nΩ) = 6 A · (1 − 5e-10), U = 6 nV, η = 5e-10.
        TheveninSource source = TheveninSource.FromVoltageAndResistance(12, 2);

        AssertRelative(6, source.LoadCurrentAmpere(1e-9), 1e-9);
        AssertRelative(6e-9, source.LoadVoltageVolt(1e-9), 1e-9);
        AssertRelative(5e-10, source.Efficiency(1e-9), 1e-9);
    }

    [Fact]
    public void AVeryLargeLoadSeesTheOpenCircuitVoltage()
    {
        // 12 V behind 2 Ω into 1 GΩ: U = 12 V · (1 − 2e-9), I = 12 nA, η = 1 − 2e-9.
        TheveninSource source = TheveninSource.FromVoltageAndResistance(12, 2);

        AssertRelative(12, source.LoadVoltageVolt(1e9), 1e-8);
        AssertRelative(12e-9, source.LoadCurrentAmpere(1e9), 1e-8);
        AssertRelative(1, source.Efficiency(1e9), 1e-8);
    }

    [Theory]
    [InlineData(8, 0.8)]
    [InlineData(0.5, 0.2)]
    public void LoadsFourTimesAboveOrBelowTheMatchGetTheSamePower(double loadOhm, double efficiency)
    {
        // With k = R_L / R_i, P / P_max = 4k / (1 + k)². k = 4 and k = 1/4 both give 16/25 = 64 %.
        // 12 V, 2 Ω: P_max = 18 W, so P = 11.52 W. η = k / (1 + k) is 80 % or 20 %.
        TheveninSource source = TheveninSource.FromVoltageAndResistance(12, 2);

        AssertRelative(11.52, source.LoadPowerWatt(loadOhm));
        AssertRelative(efficiency, source.Efficiency(loadOhm));
    }

    [Theory]
    [InlineData(0, 2)]
    [InlineData(-12, 2)]
    [InlineData(12, 0)]
    [InlineData(double.NaN, 2)]
    public void TheSourceRejectsValuesThatAreNotPositive(double openCircuitVolt, double internalOhm)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => TheveninSource.FromVoltageAndResistance(openCircuitVolt, internalOhm));
    }

    [Fact]
    public void TheNortonFormRejectsZeroCurrent()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => TheveninSource.FromVoltageAndCurrent(12, 0));
    }

    [Fact]
    public void TwoLoadPointsWithTheSameCurrentAreRejected()
    {
        Assert.Throws<ArgumentException>(() => TheveninSource.FromTwoLoads(12, 1, 11, 1));
    }

    [Theory]
    [InlineData(10, 0.25, 11.5, 1)]
    [InlineData(11, 0.25, 11, 1)]
    [InlineData(12, -1, 10, 1)]
    [InlineData(-1, 1, -2, 2)]
    public void TwoLoadPointsWithoutAPositiveSourceAreRejected(double firstVolt, double firstAmpere, double secondVolt, double secondAmpere)
    {
        // Rising voltage gives R_i < 0, equal voltages give R_i = 0, and a negative current is not a load.
        // −1 V at 1 A and −2 V at 2 A give R_i = 1 Ω and U₀ = −1 V + 1 V = 0.
        Assert.Throws<ArgumentOutOfRangeException>(() => TheveninSource.FromTwoLoads(firstVolt, firstAmpere, secondVolt, secondAmpere));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-4)]
    [InlineData(double.PositiveInfinity)]
    public void TheLoadMustBePositive(double loadOhm)
    {
        TheveninSource source = TheveninSource.FromVoltageAndResistance(12, 2);

        Assert.Throws<ArgumentOutOfRangeException>(() => source.LoadCurrentAmpere(loadOhm));
        Assert.Throws<ArgumentOutOfRangeException>(() => source.LoadPowerWatt(loadOhm));
        Assert.Throws<ArgumentOutOfRangeException>(() => source.Efficiency(loadOhm));
    }
}

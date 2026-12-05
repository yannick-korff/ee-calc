using EeCalc.Core;

namespace EeCalc.Core.Tests;

public class DcTests
{
    [Theory]
    [InlineData(OhmsLawInputs.VoltageCurrent, 12, 2)]
    [InlineData(OhmsLawInputs.VoltageResistance, 12, 6)]
    [InlineData(OhmsLawInputs.VoltagePower, 12, 24)]
    [InlineData(OhmsLawInputs.CurrentResistance, 2, 6)]
    [InlineData(OhmsLawInputs.CurrentPower, 2, 24)]
    [InlineData(OhmsLawInputs.ResistancePower, 6, 24)]
    public void EveryPairOfInputsGivesTheSameResistor(OhmsLawInputs inputs, double first, double second)
    {
        // 12 V across 6 Ω: 2 A and 24 W.
        OhmsLawResult result = OhmsLaw.Solve(inputs, first, second);

        Assert.Equal(12, result.VoltageVolt, 1e-9);
        Assert.Equal(2, result.CurrentAmpere, 1e-9);
        Assert.Equal(6, result.ResistanceOhm, 1e-9);
        Assert.Equal(24, result.PowerWatt, 1e-9);
    }

    [Fact]
    public void ResistorsAndCapacitorsCombineInOppositeWays()
    {
        Assert.Equal(3000, SeriesParallel.Series(ComponentKind.Resistor, [1000, 2000]), 1e-9);
        Assert.Equal(666.667, SeriesParallel.Parallel(ComponentKind.Resistor, [1000, 2000]), 1e-3);
        Assert.Equal(0.5e-6, SeriesParallel.Series(ComponentKind.Capacitor, [1e-6, 1e-6]), 1e-15);
        Assert.Equal(3e-6, SeriesParallel.Parallel(ComponentKind.Capacitor, [1e-6, 2e-6]), 1e-15);
        Assert.Equal(15e-6, SeriesParallel.Series(ComponentKind.Inductor, [10e-6, 5e-6]), 1e-15);
    }

    [Fact]
    public void TheCurrentDividerSplitsInverselyToTheResistance()
    {
        // 3 A into 1 Ω ∥ 2 Ω: 2 A and 1 A.
        IReadOnlyList<double> currents = SeriesParallel.ParallelCurrents(ComponentKind.Resistor, [1, 2], 3);

        Assert.Equal(2, currents[0], 1e-12);
        Assert.Equal(1, currents[1], 1e-12);
    }

    [Fact]
    public void CapacitorsInSeriesTakeVoltageInverselyToTheirCapacitance()
    {
        // 1 µF and 2 µF in series on 300 V: Q is equal, so the smaller one takes 200 V.
        IReadOnlyList<double> voltages = SeriesParallel.SeriesVoltages(ComponentKind.Capacitor, [1e-6, 2e-6], 300);

        Assert.Equal(200, voltages[0], 1e-9);
        Assert.Equal(100, voltages[1], 1e-9);
    }

    [Fact]
    public void TheMissingParallelResistorIsFound()
    {
        // 1 kΩ ∥ R = 800 Ω gives R = 4 kΩ.
        Assert.Equal(4000, SeriesParallel.MissingParallelPart(ComponentKind.Resistor, [1000], 800)!.Value, 1e-6);
        Assert.Null(SeriesParallel.MissingParallelPart(ComponentKind.Resistor, [1000], 1200));
        Assert.Null(SeriesParallel.MissingSeriesPart(ComponentKind.Resistor, [1000], 900));
    }

    [Fact]
    public void ALoadLowersTheDividerOutput()
    {
        // 10 V on 10 kΩ / 10 kΩ with a 10 kΩ load: the lower part is 5 kΩ, so 10 V · 5/15 = 3.333 V.
        var divider = new VoltageDivider(10, 10e3, 10e3, 10e3);

        Assert.Equal(5, divider.UnloadedOutputVolt, 1e-12);
        Assert.Equal(10.0 / 3, divider.OutputVolt, 1e-12);
        Assert.Equal(5000, divider.SourceResistanceOhm, 1e-9);
        Assert.Equal(-33.333, divider.LoadDeviationPercent, 1e-3);

        // Thévenin check: 5 V behind 5 kΩ into 10 kΩ gives the same 3.333 V.
        Assert.Equal(5 * 10e3 / 15e3, divider.OutputVolt, 1e-12);
    }

    [Theory]
    [InlineData(0.5, ESeries.E12)]
    [InlineData(1.0 / 11, ESeries.E6)]
    [InlineData(1.0 / 11, ESeries.E96)]
    public void RatiosThatExistInTheSeriesAreMetExactly(double ratio, ESeries series)
    {
        // 1:1 needs two equal values, 1:10 a value and its tenth. Both exist in every series.
        // IEC 60063 starts every E series with 1.0, so 10 and 100 belong to E6, E12, E24 and E96.
        DividerPair pair = DividerDesign.BestPair(ratio, 10e3, series);

        Assert.Equal(ratio, pair.Ratio, 1e-12);
        Assert.InRange(pair.TotalOhm, 10e3 / Math.Sqrt(10), 10e3 * Math.Sqrt(10));
    }

    [Fact]
    public void ABetterSeriesGivesASmallerRatioError()
    {
        // 3.3 V from 5 V.
        double ratio = 3.3 / 5;
        double errorE12 = Math.Abs(DividerDesign.BestPair(ratio, 10e3, ESeries.E12).Ratio / ratio - 1);
        double errorE96 = Math.Abs(DividerDesign.BestPair(ratio, 10e3, ESeries.E96).Ratio / ratio - 1);

        Assert.True(errorE96 <= errorE12);
        Assert.True(errorE96 < 0.002, $"E96 error {errorE96}");
    }

    [Fact]
    public void TwoLoadPointsGiveTheBatteryModel()
    {
        // 12.5 V at 1 A and 12.0 V at 11 A: R_i = 0.5 V / 10 A = 50 mΩ, U₀ = 12.5 V + 50 mV = 12.55 V.
        TheveninSource source = TheveninSource.FromTwoLoads(12.5, 1, 12.0, 11);

        Assert.Equal(0.05, source.InternalOhm, 1e-12);
        Assert.Equal(12.55, source.OpenCircuitVolt, 1e-12);
        Assert.Equal(251, source.ShortCircuitAmpere, 1e-9);
    }

    [Fact]
    public void PowerMatchingGivesHalfTheEfficiencyAndTheMostPower()
    {
        TheveninSource source = TheveninSource.FromVoltageAndResistance(10, 50);

        Assert.Equal(0.5, source.LoadPowerWatt(50), 1e-12);
        Assert.Equal(source.AvailablePowerWatt, source.LoadPowerWatt(50), 1e-12);
        Assert.Equal(0.5, source.Efficiency(50), 1e-12);
        Assert.True(source.LoadPowerWatt(49) < source.AvailablePowerWatt);
        Assert.True(source.LoadPowerWatt(51) < source.AvailablePowerWatt);
    }

    [Fact]
    public void AKettleOfOneKilowattOnTheMainsHasFiftyThreeOhms()
    {
        // Worked by hand: 1000 W at 230 V. R = U²/P = 52900 V² / 1000 W = 52.9 Ω, I = P/U = 1000 W / 230 V = 4.34783 A.
        OhmsLawResult result = OhmsLaw.Solve(OhmsLawInputs.VoltagePower, 230, 1000);

        Assert.Equal(52.9, result.ResistanceOhm, 52.9 * 1e-12);
        Assert.Equal(4.3478260869565215, result.CurrentAmpere, 4.35 * 1e-12);
        Assert.Equal(0.01890359168241966, result.ConductanceSiemens, 0.0189 * 1e-12);
    }

    [Fact]
    public void TwoCapacitorsInSeriesGiveProductOverSum()
    {
        // Worked by hand: C = C1·C2 / (C1 + C2) = 10 µF · 22 µF / 32 µF = 6.875 µF.
        // On 100 V the charge is equal, so U1 = 100 V · 22/32 = 68.75 V and U2 = 100 V · 10/32 = 31.25 V.
        Assert.Equal(6.875e-6, SeriesParallel.Series(ComponentKind.Capacitor, [10e-6, 22e-6]), 6.875e-6 * 1e-12);

        IReadOnlyList<double> voltages = SeriesParallel.SeriesVoltages(ComponentKind.Capacitor, [10e-6, 22e-6], 100);

        Assert.Equal(68.75, voltages[0], 1e-10);
        Assert.Equal(31.25, voltages[1], 1e-10);
    }

    [Fact]
    public void TheLoadedDividerMatchesItsTheveninModel()
    {
        // Worked by hand with the README example: 12 V, R1 = 10 kΩ, R2 = 4.7 kΩ, R_L = 4.7 kΩ.
        // U₀ = 12 V · 4.7/14.7 = 3.83673 V and R_i = 10 kΩ ∥ 4.7 kΩ = 3.19728 kΩ.
        // U_out = U₀ · R_L / (R_i + R_L) = 12 V · 2.35/12.35 = 2.28340 V on both ways.
        var divider = new VoltageDivider(12, 10e3, 4.7e3, 4.7e3);
        TheveninSource source = TheveninSource.FromVoltageAndResistance(divider.UnloadedOutputVolt, divider.SourceResistanceOhm);

        Assert.Equal(3.8367346938775517, divider.UnloadedOutputVolt, 1e-12);
        Assert.Equal(3197.278911564626, divider.SourceResistanceOhm, 1e-8);
        Assert.Equal(2.2834008097165994, divider.OutputVolt, 1e-12);
        Assert.Equal(divider.OutputVolt, source.LoadVoltageVolt(4.7e3), 1e-12);
    }

    [Fact]
    public void OneThirdIsExactInE24ButNotInE12()
    {
        // A ratio of 1/3 needs R1 = 2·R2. IEC 60063 lists 1.8 and 3.6 in E24, so 3.6 kΩ over 1.8 kΩ meets it exactly.
        // Of all exact E24 pairs, the total of 5.4 kΩ lies nearest to 10 kΩ on a log scale.
        // The others in range are 3.3 kΩ, 3.6 kΩ, 4.5 kΩ, 22.5 kΩ and 30 kΩ.
        // No two E12 values of IEC 60063 have the ratio 2, so E12 always misses 1/3.
        DividerPair e24 = DividerDesign.BestPair(1.0 / 3, 10e3, ESeries.E24);
        DividerPair e12 = DividerDesign.BestPair(1.0 / 3, 10e3, ESeries.E12);

        Assert.Equal(3600, e24.UpperOhm, 1e-9);
        Assert.Equal(1800, e24.LowerOhm, 1e-9);
        Assert.Equal(1.0 / 3, e24.Ratio, 1e-12);
        Assert.True(Math.Abs(e12.Ratio * 3 - 1) > 1e-6, $"E12 ratio {e12.Ratio}");
    }

    [Fact]
    public void TheNortonCurrentAndTheAvailablePowerFollowFromTheTheveninSource()
    {
        // Worked by hand: 9 V behind 1.5 Ω. I_k = 9 V / 1.5 Ω = 6 A, P_max = (9 V)² / (4 · 1.5 Ω) = 13.5 W.
        // The Norton form with 6 A parallel to 1.5 Ω gives the same source.
        TheveninSource thevenin = TheveninSource.FromVoltageAndResistance(9, 1.5);
        TheveninSource norton = TheveninSource.FromVoltageAndCurrent(9, 6);

        Assert.Equal(6, thevenin.ShortCircuitAmpere, 1e-12);
        Assert.Equal(13.5, thevenin.AvailablePowerWatt, 1e-12);
        Assert.Equal(1.5, norton.InternalOhm, 1e-12);
    }
}

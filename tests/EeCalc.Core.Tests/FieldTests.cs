using EeCalc.Core;

namespace EeCalc.Core.Tests;

public class FieldTests
{
    private const double Mu0 = PhysicalConstants.VacuumPermeability;

    [Fact]
    public void ASquareMeterAtOneMillimeterHasAboutNineNanofarad()
    {
        CapacitorField field = CapacitorGeometry.Plate(1, 1e-3, 1);

        Assert.Equal(8.854e-9, field.CapacitanceFarad, 0.001e-9);
        Assert.Equal(1000, field.MaximumFieldPerVolt, 1e-9);
    }

    [Fact]
    public void TheEarthAsASphereHasAboutSevenHundredMicrofarad()
    {
        // Worked by hand: C = 4π·ε₀·R = 4π · 8.854 pF/m · 6.371·10⁶ m = 708.9 µF.
        CapacitorField earth = CapacitorGeometry.Sphere(6.371e6, null, 1);

        Assert.Equal(709e-6, earth.CapacitanceFarad, 2e-6);
    }

    [Fact]
    public void Rg58HasAboutOneHundredPicofaradPerMeter()
    {
        // RG-58: inner conductor 0.9 mm, dielectric 2.95 mm, solid PE with εr = 2.25.
        // Data sheets give about 100 pF/m.
        CapacitorField cable = CapacitorGeometry.Coaxial(0.45e-3, 1.475e-3, 1, 2.25);

        Assert.InRange(cable.CapacitanceFarad, 95e-12, 110e-12);
    }

    [Fact]
    public void TwoEqualLayersActLikeOneDielectric()
    {
        CapacitorField layered = CapacitorGeometry.TwoLayerPlate(1, 0.5e-3, 4, 0.5e-3, 4);
        CapacitorField single = CapacitorGeometry.Plate(1, 1e-3, 4);

        Assert.Equal(single.CapacitanceFarad, layered.CapacitanceFarad, 1e-18);
        Assert.Equal(single.MaximumFieldPerVolt, layered.MaximumFieldPerVolt, 1e-9);
    }

    [Fact]
    public void AnAirGapInTheInsulationTakesMostOfTheField()
    {
        // 1 mm of εr = 4 and 0.1 mm of air: D is the same, so E_air = 4·E_insulation.
        // Effective gap 1/4 + 0.1 = 0.35 mm, so E_air = 1 V / 0.35 mm = 2857 V/m per volt.
        (double insulation, double air) = CapacitorGeometry.TwoLayerFields(1e-3, 4, 0.1e-3, 1);

        Assert.Equal(1 / 0.35e-3, air, 1e-6);
        Assert.Equal(4, air / insulation, 1e-12);
    }

    [Fact]
    public void OneAmpereInTwoConductorsOneMeterApartGivesTheOldAmpereDefinition()
    {
        // BIPM, The International System of Units (SI Brochure), 8th edition 2006, definition of the ampere (CGPM 1948):
        // 1 A in two conductors 1 m apart gives 2·10⁻⁷ N per meter of length. It was valid until 2019.
        Assert.Equal(2e-7, MagneticField.ForcePerLengthBetweenConductors(1, 1, 1), 1e-15);
        Assert.Equal(2e-7, MagneticField.FluxDensityTesla(MagneticField.StraightConductor(1, 1), 1), 1e-15);
    }

    [Fact]
    public void TheFieldInsideAConductorRisesToItsSurface()
    {
        double surface = MagneticField.StraightConductor(100, 0.005, 0.005);

        Assert.Equal(surface / 2, MagneticField.StraightConductor(100, 0.0025, 0.005), 1e-9);
        Assert.Equal(100 / (2 * 0.1), MagneticField.CircularLoop(100, 1, 0.1, 0), 1e-9);
    }

    [Fact]
    public void WheelerInSiUnitsMatchesHisFormulaInInches()
    {
        // Wheeler (Proc. IRE 16, 1928): L[µH] = r²·N² / (9r + 10l) with r and l in inches.
        // A coil of 1 inch diameter, 2 inches long, 20 turns: 0.25·400 / (4.5 + 20) = 4.082 µH.
        double perTurn = InductorGeometry.AirCoilPerTurnSquared(0.0254, 0.0508);

        Assert.Equal(4.082e-6, perTurn * 400, 0.02e-6);
    }

    [Fact]
    public void AStraightWireMatchesTerman()
    {
        // Terman, Radio Engineers' Handbook: L = 0.002·l·(2.303·lg(4l/d) − 0.75) µH with l and d in cm.
        // 1 m of 1 mm wire: 0.2·(ln 4000 − 0.75) = 1.509 µH.
        double expected = 0.002 * 100 * (2.303 * Math.Log10(4 * 100 / 0.1) - 0.75) * 1e-6;

        Assert.Equal(expected, InductorGeometry.StraightWire(1, 1e-3), 0.002e-6);
    }

    [Fact]
    public void ATurnsCountForAnInductanceGivesItBack()
    {
        double perTurn = InductorGeometry.FromInductanceFactor(250e-9);

        Assert.Equal(20, InductorGeometry.ExactTurnsFor(100e-6, perTurn), 1e-9);
    }

    [Fact]
    public void AnIdealCoreLeavesOnlyTheGap()
    {
        // With µr → ∞, Ampère's law gives B = µ₀·N·I/δ: 500 turns, 1 A, 1 mm: 0.628 T.
        var circuit = new MagneticCircuit(500, 4e-4, 0.2, 1e9, 1e-3);

        Assert.Equal(Mu0 * 500 / 1e-3, circuit.FluxDensityTesla(1), 1e-6);
        Assert.Equal(Mu0 * 500 * 500 * 4e-4 / 1e-3, circuit.InductanceHenry, 1e-6);
        Assert.Equal(1, circuit.GapEnergyShare, 1e-6);
    }

    [Fact]
    public void OneTeslaPullsWithFortyNewtonPerSquareCentimeter()
    {
        // F = B²·A / (2µ₀): the rule of thumb of about 40 N/cm² at 1 T for electromagnets.
        var circuit = new MagneticCircuit(1, 1e-4, 0.1, 1000, 1e-3);

        Assert.Equal(39.79, circuit.HoldingForceNewton(1), 0.01);
    }

    [Fact]
    public void TheGapLowersTheEffectivePermeability()
    {
        // µ_e = µr / (1 + µr·δ/l) = 2000 / (1 + 2000·0.5/100) = 181.8.
        var circuit = new MagneticCircuit(10, 1e-4, 0.1, 2000, 0.5e-3);

        Assert.Equal(2000 / 11.0, circuit.EffectivePermeability, 1e-6);
    }

    [Fact]
    public void TheTransformerEquationUses4Point44()
    {
        // Fitzgerald, Kingsley, Umans, Electric Machinery: E_rms = √2·π·f·N·Φ_max = 4.44·f·N·Φ_max.
        // 50 Hz, 1000 turns, 1.2 T peak, 10 cm²: U = 4.443·50·1000·1.2·0.001 = 266.6 V.
        double volt = Induction.SinusoidalFluxRmsVolt(50, 1000, 1.2, 1e-3);

        Assert.Equal(266.57, volt, 0.01);
        Assert.Equal(1000, Induction.TurnsForRmsVolt(volt, 50, 1.2, 1e-3), 1e-9);
    }

    [Fact]
    public void AMovingConductorAndTheForceFollowTheTextbook()
    {
        Assert.Equal(5, Induction.MovingConductorVolt(1, 0.5, 10), 1e-12);
        Assert.Equal(2, Induction.ConductorForceNewton(0.5, 4, 1), 1e-12);
        Assert.Equal(100 * 0.1 * 0.01 * 2 * Math.PI * 3000 / 60, Induction.RotatingCoilPeakVolt(100, 0.1, 0.01, 3000), 1e-9);
    }

    [Fact]
    public void TheVacuumConstantsMatchTheSpeedOfLight()
    {
        // CODATA 2022 recommended values: ε₀ = 8.8541878188·10⁻¹² F/m and µ₀ = 1.25663706127·10⁻⁶ H/m.
        // Both are tied by c² = 1/(µ₀·ε₀), and µ₀ stays within one part in a billion of 4π·10⁻⁷ H/m.
        double speedSquared = PhysicalConstants.SpeedOfLight * PhysicalConstants.SpeedOfLight;
        double product = PhysicalConstants.VacuumPermeability * PhysicalConstants.VacuumPermittivity;

        Assert.Equal(1, product * speedSquared, 1e-9);
        Assert.Equal(1, PhysicalConstants.VacuumPermeability / (4 * Math.PI * 1e-7), 1e-9);
    }

    [Fact]
    public void TheMagneticCircuitMatchesFitzgeraldExampleOnePointOne()
    {
        // Fitzgerald, Kingsley, Umans, Electric Machinery, Example 1.1: A_c = A_g = 9 cm², g = 0.050 cm, l_c = 30 cm,
        // N = 500 and µr = 70000. The book gives R_c = 3.79·10³ A/Wb, R_g = 4.42·10⁵ A/Wb and i = 0.80 A for B_c = 1.0 T.
        // L is worked by hand: L = N² / (R_c + R_g) = 250000 / 4.459·10⁵ A/Wb = 0.561 H.
        var circuit = new MagneticCircuit(500, 9e-4, 0.30, 70000, 0.050e-2);

        Assert.Equal(3.79e3, circuit.CoreReluctance, 0.005e3);
        Assert.Equal(4.42e5, circuit.GapReluctance, 0.005e5);
        Assert.Equal(0.80, circuit.CurrentForFluxDensity(1.0), 0.005);
        Assert.Equal(0.561, circuit.InductanceHenry, 0.0005);
    }

    [Fact]
    public void AFiftyOhmPolyethyleneCableHasAboutOneHundredPicofaradPerMeter()
    {
        // Worked by hand: Z₀ = 60 Ω · ln(r_a/r_i) / √εr = 60 Ω · 1.25 / 1.5 = 50 Ω for ln(r_a/r_i) = 1.25 and εr = 2.25.
        // C' = 2π·ε₀·εr / ln(r_a/r_i) = 2π · 8.8542 pF/m · 2.25 / 1.25 = 100.14 pF/m.
        // This is the same as C' = √εr / (c·Z₀) = 1.5 / (2.998·10⁸ m/s · 50 Ω) = 100.07 pF/m within the 0.1 % of the 60 Ω rounding.
        CapacitorField cable = CapacitorGeometry.Coaxial(1e-3, 1e-3 * Math.Exp(1.25), 1, 2.25);

        Assert.Equal(100.14e-12, cable.CapacitanceFarad, 0.01e-12);
        Assert.Equal(1.5 / (PhysicalConstants.SpeedOfLight * 50), cable.CapacitanceFarad, 0.1e-12);
    }

    [Fact]
    public void ACoaxialCableHasTheLowestFieldAtARadiusRatioOfE()
    {
        // Worked by hand: for a fixed r_a, E(r_i) = U / (r_i·ln(r_a/r_i)) is lowest where ln(r_a/r_i) = 1, so r_a/r_i = e.
        // Then E = U·e / r_a = 271.83 V/m per volt for r_a = 10 mm.
        double outer = 10e-3;
        double best = CapacitorGeometry.Coaxial(outer / Math.E, outer, 1, 1).MaximumFieldPerVolt;

        Assert.Equal(Math.E / outer, best, 1e-9);
        Assert.True(CapacitorGeometry.Coaxial(3e-3, outer, 1, 1).MaximumFieldPerVolt > best);
        Assert.True(CapacitorGeometry.Coaxial(4.5e-3, outer, 1, 1).MaximumFieldPerVolt > best);
    }

    [Fact]
    public void ASphereOfOneMeterRadiusHasAbout111Picofarad()
    {
        // Worked by hand: C = 4π·ε₀·r = 4π · 8.8541878188 pF/m · 1 m = 111.265 pF.
        CapacitorField sphere = CapacitorGeometry.Sphere(1, null, 1);

        Assert.Equal(111.265e-12, sphere.CapacitanceFarad, 0.001e-12);
    }

    [Fact]
    public void AirAtThreeKilovoltPerMillimeterStoresAboutFortyJoulePerCubicMeter()
    {
        // Worked by hand: w = ½·ε₀·E² = 0.5 · 8.8542·10⁻¹² F/m · (3·10⁶ V/m)² = 39.844 J/m³.
        Assert.Equal(39.844, CapacitorGeometry.EnergyDensity(3e6, 1), 0.001);
    }

    [Fact]
    public void AHelmholtzPairGivesAFlatFieldBetweenItsCoils()
    {
        // Worked by hand: two loops at the distance R give in the middle H = 2·N·I·R² / (2·(R² + R²/4)^1.5) = (4/5)^1.5·N·I/R.
        // 100 turns, 1 A and R = 0.1 m give 715.54 A/m. The first three derivatives vanish there,
        // so the field changes by far less than 0.01 % within R/20 of the middle.
        double Pair(double offset) =>
            MagneticField.CircularLoop(1, 100, 0.1, 0.05 + offset) + MagneticField.CircularLoop(1, 100, 0.1, 0.05 - offset);

        Assert.Equal(Math.Pow(0.8, 1.5) * 100 / 0.1, Pair(0), 1e-9);
        Assert.Equal(715.54, Pair(0), 0.01);
        Assert.True(Math.Abs(Pair(0.005) / Pair(0) - 1) < 1e-4);
    }

    [Fact]
    public void ARotatingCoilFollowsTheTransformerEquation()
    {
        // Worked by hand: a coil that turns at n gives û = N·B·A·2π·n/60. Its RMS value û/√2 is 4.44·f·N·B·A with f = n/60.
        // 100 turns, 0.5 T, 100 cm² and 3000 1/min give û = 100 · 0.5 · 0.01 · 314.16 = 157.08 V.
        double peak = Induction.RotatingCoilPeakVolt(100, 0.5, 0.01, 3000);

        Assert.Equal(157.08, peak, 0.01);
        Assert.Equal(Induction.SinusoidalFluxRmsVolt(50, 100, 0.5, 0.01), peak / Math.Sqrt(2), 1e-9);
    }
}

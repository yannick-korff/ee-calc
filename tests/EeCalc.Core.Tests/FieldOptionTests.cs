using EeCalc.Core;

namespace EeCalc.Core.Tests;

/// <summary>
/// Every option of the field cards at the core level: the four capacitor shapes, the five arrangements of the magnetic
/// field card, the five inductor shapes with both "Given" modes, both modes of the magnetic circuit and the six induction
/// cases. It also checks limits, the switch points between cases and the exceptions for invalid input.
/// </summary>
public class FieldOptionTests
{
    private const double Epsilon0 = PhysicalConstants.VacuumPermittivity;
    private const double Mu0 = PhysicalConstants.VacuumPermeability;

    private static void AssertRelative(double expected, double actual, double tolerance)
    {
        Assert.True(Math.Abs(actual / expected - 1) <= tolerance, $"Expected {expected}, got {actual}.");
    }

    // Capacitor: plate

    [Fact]
    public void APlateCapacitorScalesWithThePermittivity()
    {
        // C = ε₀·εr·A/d = 8.8542 pF/m · 4 · 100 cm² / 1 mm = 354.17 pF. The field U/d does not depend on εr.
        CapacitorField air = CapacitorGeometry.Plate(0.01, 1e-3, 1);
        CapacitorField filled = CapacitorGeometry.Plate(0.01, 1e-3, 4);

        AssertRelative(Epsilon0 * 4 * 0.01 / 1e-3, filled.CapacitanceFarad, 1e-12);
        AssertRelative(4 * air.CapacitanceFarad, filled.CapacitanceFarad, 1e-12);
        Assert.Equal(1000, filled.MaximumFieldPerVolt, 1e-9);
        Assert.Equal(filled.MaximumFieldPerVolt, filled.MinimumFieldPerVolt);
        Assert.Equal(4, filled.RelativePermittivityAtMaximum);
    }

    [Fact]
    public void APermittivityOfExactlyOneIsAccepted()
    {
        Assert.Equal(1, CapacitorGeometry.Plate(1, 1, 1).RelativePermittivityAtMaximum);
    }

    [Theory]
    [InlineData(0.999)]
    [InlineData(0)]
    [InlineData(-2)]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    public void APermittivityBelowOneOrNotFiniteThrows(double permittivity)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => CapacitorGeometry.Plate(1, 1e-3, permittivity));
        Assert.Throws<ArgumentOutOfRangeException>(() => CapacitorGeometry.Coaxial(1e-3, 2e-3, 1, permittivity));
        Assert.Throws<ArgumentOutOfRangeException>(() => CapacitorGeometry.Sphere(1e-3, null, permittivity));
        Assert.Throws<ArgumentOutOfRangeException>(() => CapacitorGeometry.TwoLayerPlate(1, 1e-3, 1, 1e-3, permittivity));
    }

    [Theory]
    [InlineData(0, 1e-3)]
    [InlineData(-1, 1e-3)]
    [InlineData(1, 0)]
    [InlineData(1, -1e-3)]
    [InlineData(double.NaN, 1e-3)]
    public void APlateWithoutAreaOrGapThrows(double area, double gap)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => CapacitorGeometry.Plate(area, gap, 1));
    }

    [Fact]
    public void ACapacitanceThatUnderflowsToZeroThrows()
    {
        // ε₀ · 10⁻³⁰⁰ m² / 10³⁰⁰ m is far below the smallest double, so C becomes 0 and is not a valid result.
        Assert.Throws<ArgumentOutOfRangeException>(() => CapacitorGeometry.Plate(1e-300, 1e300, 1));
    }

    [Fact]
    public void AHugePlateCapacitorStaysFinite()
    {
        // 10⁶ m² at 1 µm with εr = 10000: C = 8.8542·10⁻¹² · 10⁴ · 10⁶ / 10⁻⁶ = 8.8542·10⁴ F.
        AssertRelative(8.8541878188e4, CapacitorGeometry.Plate(1e6, 1e-6, 1e4).CapacitanceFarad, 1e-9);
    }

    // Capacitor: two-layer plates

    [Fact]
    public void TwoLayersAreTwoCapacitorsInSeries()
    {
        // 1 mm of air and 2 mm of εr = 4 on 100 cm²: C₁ = 88.542 pF and C₂ = 177.08 pF.
        // In series C = C₁·C₂ / (C₁ + C₂) = 59.028 pF, the same as ε₀·A / (d₁/εr₁ + d₂/εr₂) = ε₀ · 0.01 / 1.5 mm.
        CapacitorField layered = CapacitorGeometry.TwoLayerPlate(0.01, 1e-3, 1, 2e-3, 4);
        double first = CapacitorGeometry.Plate(0.01, 1e-3, 1).CapacitanceFarad;
        double second = CapacitorGeometry.Plate(0.01, 2e-3, 4).CapacitanceFarad;

        AssertRelative(first * second / (first + second), layered.CapacitanceFarad, 1e-12);
        AssertRelative(59.028e-12, layered.CapacitanceFarad, 1e-4);
    }

    [Fact]
    public void TheLayerVoltagesAddUpToTheAppliedVoltage()
    {
        // Effective gap 1 mm / 1 + 2 mm / 4 = 1.5 mm. E₁ = 1 / 1.5 mm = 666.67 V/m and E₂ = E₁/4 = 166.67 V/m per volt.
        // U₁ = E₁·d₁ = 0.6667 and U₂ = E₂·d₂ = 0.3333 per volt, so the thin air layer takes two thirds of the voltage.
        (double first, double second) = CapacitorGeometry.TwoLayerFields(1e-3, 1, 2e-3, 4);

        Assert.Equal(1 / 1.5e-3, first, 1e-9);
        Assert.Equal(1 / 6e-3, second, 1e-9);
        Assert.Equal(1, first * 1e-3 + second * 2e-3, 1e-12);
    }

    [Fact]
    public void TheLayerOrderDoesNotChangeTheMaximumField()
    {
        // The layer with the lower εr carries the higher field, whichever of the two inputs it is.
        CapacitorField airFirst = CapacitorGeometry.TwoLayerPlate(1, 1e-3, 1, 2e-3, 4);
        CapacitorField airSecond = CapacitorGeometry.TwoLayerPlate(1, 2e-3, 4, 1e-3, 1);

        Assert.Equal(airFirst.CapacitanceFarad, airSecond.CapacitanceFarad, 1e-20);
        Assert.Equal(airFirst.MaximumFieldPerVolt, airSecond.MaximumFieldPerVolt, 1e-9);
        Assert.Equal(airFirst.MinimumFieldPerVolt, airSecond.MinimumFieldPerVolt, 1e-9);
        Assert.Equal(1, airFirst.RelativePermittivityAtMaximum);
        Assert.Equal(1, airSecond.RelativePermittivityAtMaximum);
        Assert.Equal(4, airFirst.MaximumFieldPerVolt / airFirst.MinimumFieldPerVolt, 1e-12);
    }

    [Fact]
    public void EqualPermittivitiesGiveTheSameFieldInBothLayers()
    {
        // With εr₁ = εr₂ the switch point between the two layers is reached, and both fields are U/(d₁ + d₂).
        CapacitorField layered = CapacitorGeometry.TwoLayerPlate(1, 1e-3, 3, 4e-3, 3);

        Assert.Equal(200, layered.MaximumFieldPerVolt, 1e-9);
        Assert.Equal(layered.MaximumFieldPerVolt, layered.MinimumFieldPerVolt, 1e-9);
        Assert.Equal(3, layered.RelativePermittivityAtMaximum);
    }

    [Fact]
    public void AVeryThinSecondLayerLeavesThePlateCapacitor()
    {
        // d₂ = 1 nm next to d₁ = 1 mm changes the effective gap by 10⁻⁶ of its value.
        CapacitorField layered = CapacitorGeometry.TwoLayerPlate(1, 1e-3, 2, 1e-9, 2);

        AssertRelative(CapacitorGeometry.Plate(1, 1e-3, 2).CapacitanceFarad, layered.CapacitanceFarad, 2e-6);
    }

    [Fact]
    public void ATwoLayerPlateWithAZeroLayerThrows()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => CapacitorGeometry.TwoLayerPlate(1, 0, 1, 1e-3, 4));
        Assert.Throws<ArgumentOutOfRangeException>(() => CapacitorGeometry.TwoLayerPlate(1, 1e-3, 1, 0, 4));
        Assert.Throws<ArgumentOutOfRangeException>(() => CapacitorGeometry.TwoLayerPlate(0, 1e-3, 1, 1e-3, 4));
    }

    // Capacitor: coaxial cylinders

    [Fact]
    public void ACoaxialCapacitorHasItsHighestFieldAtTheInnerConductor()
    {
        // r_i = 0.5 mm, r_a = 1 mm, εr = 1, l = 1 m: ln 2 = 0.69315.
        // C = 2π·ε₀ / ln 2 = 55.633 pF / 0.69315 = 80.261 pF, E(r_i) = 1 / (0.5 mm · ln 2) = 2885.4 V/m
        // and E(r_a) = 1442.7 V/m per volt.
        CapacitorField coax = CapacitorGeometry.Coaxial(0.5e-3, 1e-3, 1, 1);

        AssertRelative(80.261e-12, coax.CapacitanceFarad, 1e-4);
        AssertRelative(2885.39, coax.MaximumFieldPerVolt, 1e-5);
        AssertRelative(1442.70, coax.MinimumFieldPerVolt, 1e-5);
        Assert.Equal(2, coax.MaximumFieldPerVolt / coax.MinimumFieldPerVolt, 1e-12);
    }

    [Fact]
    public void ANarrowCoaxialGapActsLikeAPlateCapacitor()
    {
        // For r_a = r_i·(1 + 10⁻⁶), ln(r_a/r_i) ≈ d/r_i, so C ≈ ε₀·2π·r_i·l / d, a plate of the area 2π·r_i·l.
        double inner = 0.1;
        double gap = 1e-7;
        CapacitorField coax = CapacitorGeometry.Coaxial(inner, inner + gap, 1, 1);

        AssertRelative(Epsilon0 * 2 * Math.PI * inner / gap, coax.CapacitanceFarad, 1e-6);
        AssertRelative(1 / gap, coax.MaximumFieldPerVolt, 1e-6);
    }

    [Theory]
    [InlineData(1e-3, 1e-3)]
    [InlineData(2e-3, 1e-3)]
    public void ACoaxialOuterRadiusNotAboveTheInnerThrows(double inner, double outer)
    {
        Assert.Throws<ArgumentException>(() => CapacitorGeometry.Coaxial(inner, outer, 1, 1));
    }

    [Fact]
    public void ACoaxialCapacitorWithoutLengthThrows()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => CapacitorGeometry.Coaxial(1e-3, 2e-3, 0, 1));
        Assert.Throws<ArgumentOutOfRangeException>(() => CapacitorGeometry.Coaxial(0, 2e-3, 1, 1));
    }

    [Fact]
    public void TinyCoaxialRadiiKeepAFiniteField()
    {
        // r_i = 10⁻³⁰⁰ m and r_a = 1.25·10⁻³⁰⁰ m: E(r_i) = 1 / (10⁻³⁰⁰ · ln 1.25) = 4.48·10³⁰⁰ V/m per volt, still a double.
        CapacitorField coax = CapacitorGeometry.Coaxial(1e-300, 1.25e-300, 1, 1);

        AssertRelative(1 / (1e-300 * Math.Log(1.25)), coax.MaximumFieldPerVolt, 1e-12);
    }

    [Fact]
    public void ACoaxialFieldThatOverflowsThrows()
    {
        // r_i = 10⁻³¹⁰ m gives 1 / (10⁻³¹⁰ · ln 1.25) = 4.5·10³¹⁰ V/m, more than the largest double.
        Assert.Throws<ArgumentOutOfRangeException>(() => CapacitorGeometry.Coaxial(1e-310, 1.25e-310, 1, 1));
    }

    // Capacitor: concentric spheres and single sphere

    [Fact]
    public void ConcentricSpheresHaveTheFieldRatioOfTheSquaredRadii()
    {
        // r_i = 1 mm, r_a = 2 mm: C = 4π·ε₀·r_i·r_a / (r_a − r_i) = 4π·ε₀ · 2 mm = 0.22253 pF.
        // E(r_i) = r_a / (r_i·(r_a − r_i)) = 2000 V/m and E(r_a) = r_i / (r_a·(r_a − r_i)) = 500 V/m per volt.
        CapacitorField sphere = CapacitorGeometry.Sphere(1e-3, 2e-3, 1);

        AssertRelative(4 * Math.PI * Epsilon0 * 2e-3, sphere.CapacitanceFarad, 1e-12);
        Assert.Equal(2000, sphere.MaximumFieldPerVolt, 1e-9);
        Assert.Equal(500, sphere.MinimumFieldPerVolt, 1e-9);
    }

    [Fact]
    public void ASphereHasTheLowestFieldAtARadiusRatioOfTwo()
    {
        // For a fixed r_a, E(r_i) = r_a / (r_i·(r_a − r_i)) is lowest where r_i·(r_a − r_i) is largest, at r_i = r_a/2.
        // Then E = 4 / r_a = 400 V/m per volt for r_a = 10 mm.
        double best = CapacitorGeometry.Sphere(5e-3, 10e-3, 1).MaximumFieldPerVolt;

        Assert.Equal(400, best, 1e-9);
        Assert.True(CapacitorGeometry.Sphere(4e-3, 10e-3, 1).MaximumFieldPerVolt > best);
        Assert.True(CapacitorGeometry.Sphere(6e-3, 10e-3, 1).MaximumFieldPerVolt > best);
    }

    [Fact]
    public void ASingleSphereHasNoFieldAtAnOuterElectrode()
    {
        // Without an outer sphere: C = 4π·ε₀·εr·r_i and E = U / r_i, so 1 mm gives 1000 V/m per volt.
        CapacitorField sphere = CapacitorGeometry.Sphere(1e-3, null, 2);

        AssertRelative(4 * Math.PI * Epsilon0 * 2 * 1e-3, sphere.CapacitanceFarad, 1e-12);
        Assert.Equal(1000, sphere.MaximumFieldPerVolt, 1e-9);
        Assert.Equal(0, sphere.MinimumFieldPerVolt);
    }

    [Fact]
    public void AFarOuterSphereGivesTheSingleSphere()
    {
        // r_i·r_a / (r_a − r_i) tends to r_i for r_a → ∞. With r_a = 10¹² · r_i the difference is 10⁻¹².
        CapacitorField far = CapacitorGeometry.Sphere(1, 1e12, 1);
        CapacitorField single = CapacitorGeometry.Sphere(1, null, 1);

        AssertRelative(single.CapacitanceFarad, far.CapacitanceFarad, 1e-9);
        AssertRelative(single.MaximumFieldPerVolt, far.MaximumFieldPerVolt, 1e-9);
    }

    [Theory]
    [InlineData(1e-3, 1e-3)]
    [InlineData(2e-3, 1e-3)]
    public void ASphereOuterRadiusNotAboveTheInnerThrows(double inner, double outer)
    {
        Assert.Throws<ArgumentException>(() => CapacitorGeometry.Sphere(inner, outer, 1));
    }

    [Fact]
    public void ASphereWithoutRadiusThrows()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => CapacitorGeometry.Sphere(0, null, 1));
        Assert.Throws<ArgumentOutOfRangeException>(() => CapacitorGeometry.Sphere(-1e-3, 2e-3, 1));
    }

    [Fact]
    public void TheEnergyDensityRisesWithPermittivityAndTheSquareOfTheField()
    {
        // w = ½·ε₀·εr·E²: doubling E gives 4 times w, and εr = 3 gives 3 times w.
        double reference = CapacitorGeometry.EnergyDensity(1e6, 1);

        AssertRelative(0.5 * Epsilon0 * 1e12, reference, 1e-12);
        AssertRelative(4 * reference, CapacitorGeometry.EnergyDensity(2e6, 1), 1e-12);
        AssertRelative(3 * reference, CapacitorGeometry.EnergyDensity(1e6, 3), 1e-12);
        Assert.Equal(0, CapacitorGeometry.EnergyDensity(0, 1));
    }

    // Magnetic field: straight conductor

    [Fact]
    public void AStraightConductorFieldFallsWithTheDistance()
    {
        // H = I / (2π·r) = 100 A / (2π · 50 mm) = 318.31 A/m, and twice the distance gives half the field.
        Assert.Equal(318.310, MagneticField.StraightConductor(100, 0.05), 0.001);
        Assert.Equal(159.155, MagneticField.StraightConductor(100, 0.1), 0.001);
    }

    [Fact]
    public void TheConductorFieldIsContinuousAtItsSurface()
    {
        // At r = R, I·r / (2π·R²) and I / (2π·r) are equal. This is the switch point between inside and outside.
        double justInside = MagneticField.StraightConductor(100, 0.005 * (1 - 1e-12), 0.005);
        double atSurface = MagneticField.StraightConductor(100, 0.005, 0.005);
        double withoutRadius = MagneticField.StraightConductor(100, 0.005);

        AssertRelative(withoutRadius, atSurface, 1e-15);
        AssertRelative(atSurface, justInside, 1e-9);
    }

    [Fact]
    public void TheRadiusDoesNotChangeTheFieldOutside()
    {
        Assert.Equal(MagneticField.StraightConductor(100, 0.05), MagneticField.StraightConductor(100, 0.05, 0.005));
    }

    [Fact]
    public void TheFieldAtTheConductorCenterIsZero()
    {
        // H = I·r / (2π·R²) tends to 0 at the axis. A tiny distance of 1 nm in 5 mm gives 6.37·10⁻⁴ A/m for 100 A.
        AssertRelative(100 * 1e-9 / (2 * Math.PI * 25e-6), MagneticField.StraightConductor(100, 1e-9, 0.005), 1e-12);
    }

    [Fact]
    public void ANegativeCurrentReversesTheField()
    {
        Assert.Equal(-MagneticField.StraightConductor(100, 0.05), MagneticField.StraightConductor(-100, 0.05));
        Assert.Equal(0, MagneticField.StraightConductor(0, 0.05));
    }

    [Theory]
    [InlineData(0, null)]
    [InlineData(-0.01, null)]
    [InlineData(0.01, 0.0)]
    [InlineData(0.01, -0.005)]
    public void AStraightConductorWithoutDistanceOrRadiusThrows(double distance, double? radius)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => MagneticField.StraightConductor(100, distance, radius));
    }

    [Fact]
    public void ANotFiniteCurrentThrows()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => MagneticField.StraightConductor(double.NaN, 0.05));
        Assert.Throws<ArgumentOutOfRangeException>(() => MagneticField.LongSolenoid(double.PositiveInfinity, 10, 0.1));
    }

    // Magnetic field: parallel conductors

    [Fact]
    public void ParallelCurrentsInTheSameDirectionAttract()
    {
        // F' = µ₀·I₁·I₂ / (2π·a) = 2·10⁻⁷ · 100 · 100 / 0.05 = 0.04 N/m, positive for attraction.
        Assert.Equal(0.04, MagneticField.ForcePerLengthBetweenConductors(100, 100, 0.05), 1e-10);
    }

    [Fact]
    public void OppositeCurrentsRepel()
    {
        Assert.Equal(-0.04, MagneticField.ForcePerLengthBetweenConductors(100, -100, 0.05), 1e-10);
        Assert.Equal(-0.04, MagneticField.ForcePerLengthBetweenConductors(-100, 100, 0.05), 1e-10);
    }

    [Fact]
    public void WithoutASecondCurrentThereIsNoForce()
    {
        Assert.Equal(0, MagneticField.ForcePerLengthBetweenConductors(100, 0, 0.05));
    }

    [Fact]
    public void AShortCircuitCurrentGivesAKilonewtonForce()
    {
        // F' = 2·10⁻⁷ · (50 kA)² / 0.2 m = 2500 N/m. The force grows with the square of the current.
        Assert.Equal(2500, MagneticField.ForcePerLengthBetweenConductors(50e3, 50e3, 0.2), 1e-3);
    }

    [Fact]
    public void ParallelConductorsWithoutDistanceThrow()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => MagneticField.ForcePerLengthBetweenConductors(1, 1, 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => MagneticField.ForcePerLengthBetweenConductors(double.NaN, 1, 1));
    }

    // Magnetic field: circular loop on its axis

    [Fact]
    public void ALoopWithoutAxialDistanceGivesTheCenterField()
    {
        // At x = 0: H = N·I / (2R) = 10 · 2 A / (2 · 50 mm) = 200 A/m.
        Assert.Equal(200, MagneticField.CircularLoop(2, 10, 0.05, 0), 1e-9);
    }

    [Fact]
    public void ALoopAtOneRadiusOnTheAxisHasAThirdOfTheCenterField()
    {
        // At x = R: H = N·I·R² / (2·(2R²)^1.5) = N·I / (2R) / 2^1.5 = 0.35355 of the center field.
        double center = MagneticField.CircularLoop(1, 1, 0.1, 0);

        AssertRelative(center / Math.Pow(2, 1.5), MagneticField.CircularLoop(1, 1, 0.1, 0.1), 1e-12);
    }

    [Fact]
    public void ALoopFarAwayActsLikeADipole()
    {
        // For x ≫ R, H ≈ N·I·R² / (2·x³). At x = 100·R the error is (1 + 10⁻⁴)^−1.5 − 1 ≈ −1.5·10⁻⁴.
        double far = MagneticField.CircularLoop(1, 1, 0.01, 1);

        AssertRelative(1e-4 / 2, far, 2e-4);
    }

    [Theory]
    [InlineData(0, 0.05, 0)]
    [InlineData(-1, 0.05, 0)]
    [InlineData(1, 0, 0)]
    [InlineData(1, 0.05, -0.01)]
    public void ALoopWithoutTurnsRadiusOrWithNegativeAxialDistanceThrows(int turns, double radius, double axialDistance)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => MagneticField.CircularLoop(1, turns, radius, axialDistance));
    }

    // Magnetic field: long solenoid and toroid

    [Fact]
    public void ALongSolenoidHasNTimesIOverLength()
    {
        // H = N·I / l = 100 · 1 A / 50 mm = 2000 A/m, B = µ₀ · 2000 A/m = 2.513 mT in air.
        double field = MagneticField.LongSolenoid(1, 100, 0.05);

        Assert.Equal(2000, field, 1e-9);
        AssertRelative(Mu0 * 2000, MagneticField.FluxDensityTesla(field, 1), 1e-12);
    }

    [Fact]
    public void AToroidAtItsMeanRadiusIsASolenoidOfTheMeanPathLength()
    {
        // H = N·I / (2π·r), the same as a solenoid of the length 2π·r: 100 · 1 A / (2π · 50 mm) = 318.31 A/m.
        Assert.Equal(318.310, MagneticField.Toroid(1, 100, 0.05), 0.001);
        Assert.Equal(MagneticField.LongSolenoid(1, 100, 2 * Math.PI * 0.05), MagneticField.Toroid(1, 100, 0.05), 1e-9);
    }

    [Fact]
    public void TheCorePermeabilityMultipliesTheFluxDensity()
    {
        // B = µ₀·µr·H: 2000 A/m in µr = 1000 gives 2.513 T in the linear model.
        AssertRelative(Mu0 * 1000 * 2000, MagneticField.FluxDensityTesla(2000, 1000), 1e-12);
        AssertRelative(2.5133, MagneticField.FluxDensityTesla(2000, 1000), 1e-4);
    }

    [Fact]
    public void ACoilWithoutTurnsOrLengthThrows()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => MagneticField.LongSolenoid(1, 0, 0.05));
        Assert.Throws<ArgumentOutOfRangeException>(() => MagneticField.LongSolenoid(1, 10, 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => MagneticField.Toroid(1, 0, 0.05));
        Assert.Throws<ArgumentOutOfRangeException>(() => MagneticField.Toroid(1, 10, 0));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(double.NaN)]
    public void AFluxDensityWithoutPositivePermeabilityThrows(double permeability)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => MagneticField.FluxDensityTesla(1000, permeability));
    }

    // Magnetic field: solenoid with its diameter, in the centre

    [Fact]
    public void ASolenoidAsLongAsWideHasTwentyNinePercentLessField()
    {
        // H = N·I / √(l² + D²) = 100 · 1 A / √(2 · (50 mm)²) = 1414.21 A/m, against N·I / l = 2000 A/m for a long solenoid.
        double field = MagneticField.SolenoidCenter(1, 100, 0.05, 0.05);

        Assert.Equal(1414.21, field, 0.01);
        Assert.Equal(1 / Math.Sqrt(2), field / MagneticField.LongSolenoid(1, 100, 0.05), 1e-12);
    }

    [Fact]
    public void AVeryLongSolenoidGivesNTimesIOverLength()
    {
        // l = 1 m and D = 1 mm: 1 / √(1 + 10⁻⁶) = 1 − 5·10⁻⁷.
        AssertRelative(MagneticField.LongSolenoid(1, 100, 1), MagneticField.SolenoidCenter(1, 100, 1, 1e-3), 1e-6);
    }

    [Fact]
    public void TheSolenoidCentreIsTheSumOfItsLoops()
    {
        // 1000 single loops of the radius D/2, spread evenly over l = 40 mm with D = 20 mm, add up to the integral
        // N·I / √(l² + D²) = 1000 · 1 A / √(1600 + 400) mm = 22360.7 A/m. The sum of evenly spaced loops differs by far less than 0.01 %.
        double sum = 0;

        for (int k = 0; k < 1000; k++)
        {
            double position = (k + 0.5) / 1000 * 0.04 - 0.02;
            sum += MagneticField.CircularLoop(1, 1, 0.01, Math.Abs(position));
        }

        AssertRelative(MagneticField.SolenoidCenter(1, 1000, 0.04, 0.02), sum, 1e-4);
        Assert.Equal(22360.7, MagneticField.SolenoidCenter(1, 1000, 0.04, 0.02), 0.1);
    }

    [Fact]
    public void AHugeSolenoidDoesNotOverflow()
    {
        // l = D = 10²⁰⁰ m: l² + D² would overflow, but √(l² + D²) = √2 · 10²⁰⁰ m is a double.
        AssertRelative(1e-200 / Math.Sqrt(2), MagneticField.SolenoidCenter(1, 1, 1e200, 1e200), 1e-12);
    }

    [Fact]
    public void ASolenoidWithoutTurnsLengthOrDiameterThrows()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => MagneticField.SolenoidCenter(1, 0, 0.05, 0.05));
        Assert.Throws<ArgumentOutOfRangeException>(() => MagneticField.SolenoidCenter(1, 100, 0, 0.05));
        Assert.Throws<ArgumentOutOfRangeException>(() => MagneticField.SolenoidCenter(1, 100, 0.05, 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => MagneticField.SolenoidCenter(double.NaN, 100, 0.05, 0.05));
    }

    // Inductor: air coil (Wheeler)

    [Fact]
    public void AVeryLongAirCoilGivesTheTextbookSolenoid()
    {
        // L₁ = µ₀·π·r² / (l + 0.9·r) tends to µ₀·A / l. For D = 10 mm and l = 100 m, 0.9·r / l = 4.5·10⁻⁵.
        double perTurn = InductorGeometry.AirCoilPerTurnSquared(0.01, 100);

        AssertRelative(Mu0 * Math.PI * 25e-6 / 100, perTurn, 1e-4);
    }

    [Fact]
    public void TheAirCoilOfTheReadmeHasTwentyMicrohenry()
    {
        // D = 20 mm, l = 40 mm, N = 50: L = µ₀ · 2500 · π · (10 mm)² / (40 mm + 9 mm) = 20.142 µH.
        double perTurn = InductorGeometry.AirCoilPerTurnSquared(0.02, 0.04);

        AssertRelative(20.142e-6, perTurn * 50 * 50, 1e-4);
    }

    [Fact]
    public void AShortAirCoilAtTheAccuracyLimitStillComputes()
    {
        // At l = 0.8·r, the limit of Wheeler's 1 % accuracy, the denominator is l + 0.9·r = 1.7·r.
        double radius = 0.01;
        double perTurn = InductorGeometry.AirCoilPerTurnSquared(2 * radius, 0.8 * radius);

        AssertRelative(Mu0 * Math.PI * radius / 1.7, perTurn, 1e-12);
    }

    [Fact]
    public void AnAirCoilWithoutSizeThrows()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => InductorGeometry.AirCoilPerTurnSquared(0, 0.04));
        Assert.Throws<ArgumentOutOfRangeException>(() => InductorGeometry.AirCoilPerTurnSquared(0.02, 0));
    }

    // Inductor: toroid

    [Fact]
    public void ARectangularToroidFollowsTheLogarithm()
    {
        // r_i = 10 mm, r_a = 20 mm, h = 10 mm, µr = 2000: L₁ = µ₀ · 2000 · 0.01 · ln 2 / (2π) = 2.7726 µH.
        double perTurn = InductorGeometry.ToroidPerTurnSquared(0.01, 0.02, 0.01, 2000);

        AssertRelative(Mu0 * 2000 * 0.01 * Math.Log(2) / (2 * Math.PI), perTurn, 1e-12);
        AssertRelative(2.7726e-6, perTurn, 1e-4);
    }

    [Fact]
    public void AThinToroidActsLikeAClosedCore()
    {
        // For r_a → r_i, ln(r_a/r_i) ≈ 2·(r_a − r_i) / (r_a + r_i), so L₁ ≈ µ₀·µr·A / l_m with A = h·(r_a − r_i)
        // and l_m = π·(r_a + r_i). For r_a/r_i = 1.001, the two differ by about 10⁻⁷.
        double toroid = InductorGeometry.ToroidPerTurnSquared(0.1, 0.1001, 0.01, 1000);
        double closed = InductorGeometry.ClosedCorePerTurnSquared(0.01 * 0.0001, Math.PI * 0.2001, 1000);

        AssertRelative(closed, toroid, 1e-6);
    }

    [Theory]
    [InlineData(0.02, 0.02)]
    [InlineData(0.02, 0.01)]
    [InlineData(0.01, double.PositiveInfinity)]
    [InlineData(0.01, double.NaN)]
    public void AToroidOuterRadiusNotAboveTheInnerThrows(double inner, double outer)
    {
        Assert.Throws<ArgumentException>(() => InductorGeometry.ToroidPerTurnSquared(inner, outer, 0.01, 1000));
    }

    [Fact]
    public void AToroidWithoutHeightOrPermeabilityThrows()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => InductorGeometry.ToroidPerTurnSquared(0.01, 0.02, 0, 1000));
        Assert.Throws<ArgumentOutOfRangeException>(() => InductorGeometry.ToroidPerTurnSquared(0.01, 0.02, 0.01, 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => InductorGeometry.ToroidPerTurnSquared(0, 0.02, 0.01, 1000));
    }

    // Inductor: toroid with a round cross-section

    [Fact]
    public void ARoundToroidFollowsTheMeanAndSectionRadius()
    {
        // r_i = 10 mm, r_a = 20 mm, µr = 2000: R = 15 mm, a = 5 mm, R − √(R² − a²) = 15 mm − √200 mm = 0.857864 mm.
        // L₁ = µ₀ · 2000 · 0.857864·10⁻³ m = 2.15605 µH. The form (√r_a − √r_i)²/2 gives the same 0.857864 mm.
        double perTurn = InductorGeometry.RoundToroidPerTurnSquared(0.01, 0.02, 2000);

        AssertRelative(Mu0 * 2000 * (0.015 - Math.Sqrt(0.015 * 0.015 - 0.005 * 0.005)), perTurn, 1e-12);
        AssertRelative(2.15605e-6, perTurn, 1e-5);
    }

    [Fact]
    public void ARoundSectionHasLessInductanceThanTheRectangleAroundIt()
    {
        // The circle of the diameter r_a − r_i fits into the rectangle of the height h = r_a − r_i, so it holds less flux.
        // 2.15605 µH against µ₀ · 2000 · 0.01 · ln 2 / (2π) = 2.77259 µH.
        double round = InductorGeometry.RoundToroidPerTurnSquared(0.01, 0.02, 2000);
        double rectangular = InductorGeometry.ToroidPerTurnSquared(0.01, 0.02, 0.01, 2000);

        Assert.True(round < rectangular);
        AssertRelative(2.77259e-6, rectangular, 1e-5);
    }

    [Fact]
    public void AThinRoundToroidActsLikeAClosedCore()
    {
        // For a ≪ R, R − √(R² − a²) ≈ a²/(2R), so L₁ ≈ µ₀·µr·π·a² / (2π·R), a closed core with A = π·a² and l_m = 2π·R.
        // r_i = 100 mm and r_a = 100.1 mm give a = 0.05 mm and R = 100.05 mm. The next term is a²/(4R²) ≈ 6·10⁻⁸.
        double round = InductorGeometry.RoundToroidPerTurnSquared(0.1, 0.1001, 1000);
        double closed = InductorGeometry.ClosedCorePerTurnSquared(Math.PI * 0.05e-3 * 0.05e-3, 2 * Math.PI * 0.10005, 1000);

        AssertRelative(closed, round, 1e-6);
    }

    [Theory]
    [InlineData(0.02, 0.02)]
    [InlineData(0.02, 0.01)]
    [InlineData(0.01, double.PositiveInfinity)]
    public void ARoundToroidOuterRadiusNotAboveTheInnerThrows(double inner, double outer)
    {
        Assert.Throws<ArgumentException>(() => InductorGeometry.RoundToroidPerTurnSquared(inner, outer, 1000));
    }

    [Fact]
    public void ARoundToroidWithoutInnerRadiusOrPermeabilityThrows()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => InductorGeometry.RoundToroidPerTurnSquared(0, 0.02, 1000));
        Assert.Throws<ArgumentOutOfRangeException>(() => InductorGeometry.RoundToroidPerTurnSquared(0.01, 0.02, 0));
    }

    // Inductor: closed core and inductance factor

    [Fact]
    public void AClosedCoreHasMuTimesAreaOverPath()
    {
        // A = 20 mm², l_m = 40 mm, µr = 2000: L₁ = µ₀ · 2000 · 20·10⁻⁶ / 0.04 = 1.2566 µH, so 50 turns give 3.1416 mH.
        double perTurn = InductorGeometry.ClosedCorePerTurnSquared(20e-6, 0.04, 2000);

        AssertRelative(Mu0 * 2000 * 20e-6 / 0.04, perTurn, 1e-12);
        AssertRelative(3.1416e-3, perTurn * 50 * 50, 1e-4);
    }

    [Fact]
    public void AClosedCoreWithoutSizeOrPermeabilityThrows()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => InductorGeometry.ClosedCorePerTurnSquared(0, 0.04, 2000));
        Assert.Throws<ArgumentOutOfRangeException>(() => InductorGeometry.ClosedCorePerTurnSquared(20e-6, 0, 2000));
        Assert.Throws<ArgumentOutOfRangeException>(() => InductorGeometry.ClosedCorePerTurnSquared(20e-6, 0.04, 0));
    }

    [Fact]
    public void AnInductanceFactorIsTheSingleTurnInductance()
    {
        // A_L = 250 nH and N = 20: L = 250 nH · 400 = 100 µH.
        Assert.Equal(250e-9, InductorGeometry.FromInductanceFactor(250e-9));
        Assert.Throws<ArgumentOutOfRangeException>(() => InductorGeometry.FromInductanceFactor(0));
        Assert.Throws<ArgumentOutOfRangeException>(() => InductorGeometry.FromInductanceFactor(double.PositiveInfinity));
    }

    // Inductor: the "Given" modes Turns N and Inductance L

    [Theory]
    [InlineData(1)]
    [InlineData(7)]
    [InlineData(1000)]
    public void TurnsAndInductanceAreInverse(int turns)
    {
        // L = L₁·N² and N = √(L/L₁) give the turns back for every shape.
        double perTurn = InductorGeometry.AirCoilPerTurnSquared(0.02, 0.04);

        Assert.Equal(turns, InductorGeometry.ExactTurnsFor(perTurn * turns * turns, perTurn), 1e-9 * turns);
    }

    [Fact]
    public void AnInductanceBelowOneTurnGivesLessThanOneTurn()
    {
        // L = L₁/4 needs N = 0.5. The card rounds it up to one whole turn.
        Assert.Equal(0.5, InductorGeometry.ExactTurnsFor(25e-9, 100e-9), 1e-12);
    }

    [Fact]
    public void TurnsForAZeroInductanceThrow()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => InductorGeometry.ExactTurnsFor(0, 100e-9));
        Assert.Throws<ArgumentOutOfRangeException>(() => InductorGeometry.ExactTurnsFor(1e-6, 0));
    }

    // Inductor: straight wire (Rosa)

    [Fact]
    public void OneMeterOfOneMillimeterWireHasAboutOnePointFiveMicrohenry()
    {
        // L = µ₀·l / (2π) · (ln(2l/r) − 3/4) = 2·10⁻⁷ H/m · 1 m · (ln 4000 − 0.75) = 2·10⁻⁷ · 7.5441 = 1.5088 µH.
        AssertRelative(1.5088e-6, InductorGeometry.StraightWire(1, 1e-3), 1e-4);
    }

    [Fact]
    public void ALongerWireHasMoreThanProportionalInductance()
    {
        // Ten times the length gives 10 · (ln 40000 − 0.75) / (ln 4000 − 0.75) = 13.05 times the inductance.
        double ratio = InductorGeometry.StraightWire(10, 1e-3) / InductorGeometry.StraightWire(1, 1e-3);

        Assert.Equal(10 * (Math.Log(40000) - 0.75) / (Math.Log(4000) - 0.75), ratio, 1e-9);
        Assert.True(ratio > 10);
    }

    [Fact]
    public void AWireJustAboveTheLogarithmLimitComputes()
    {
        // ln(2l/r) − 3/4 > 0 needs l/d > e^0.75 / 4 = 0.529. With l = 0.6 mm and d = 1 mm, ln 2.4 − 0.75 = 0.1255.
        AssertRelative(2e-7 * 0.6e-3 * (Math.Log(2.4) - 0.75), InductorGeometry.StraightWire(0.6e-3, 1e-3), 1e-6);
    }

    [Fact]
    public void AWireShorterThanTheLogarithmLimitThrows()
    {
        // l = 0.5 mm and d = 1 mm: ln 2 − 0.75 = −0.057, so the formula gives no positive inductance.
        Assert.Throws<ArgumentException>(() => InductorGeometry.StraightWire(0.5e-3, 1e-3));
    }

    [Fact]
    public void AWireWithoutLengthOrDiameterThrows()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => InductorGeometry.StraightWire(0, 1e-3));
        Assert.Throws<ArgumentOutOfRangeException>(() => InductorGeometry.StraightWire(1, 0));
    }

    // Magnetic circuit: given current and given flux density

    [Fact]
    public void TheReadmeCircuitHasNineMillihenry()
    {
        // N = 200, A = 100 mm², µr = 2000, l_Fe = 100 mm, δ = 0.5 mm.
        // R_core = 0.1 / (µ₀ · 2000 · 10⁻⁴) = 0.39789 MA/Wb, R_gap = 0.5·10⁻³ / (µ₀ · 10⁻⁴) = 3.9789 MA/Wb.
        // L = 200² / 4.3768 MA/Wb = 9.1392 mH and B = 200 · 1 A / 4.3768 MA/Wb / 10⁻⁴ m² = 0.45696 T.
        var circuit = new MagneticCircuit(200, 1e-4, 0.1, 2000, 0.5e-3);

        AssertRelative(0.397887e6, circuit.CoreReluctance, 1e-5);
        AssertRelative(3.97887e6, circuit.GapReluctance, 1e-5);
        AssertRelative(9.13918e-3, circuit.InductanceHenry, 1e-5);
        AssertRelative(0.456959, circuit.FluxDensityTesla(1), 1e-5);
    }

    [Theory]
    [InlineData(0.3)]
    [InlineData(-0.3)]
    [InlineData(1e-9)]
    public void CurrentAndFluxDensityAreInverse(double fluxDensity)
    {
        // The "Given" select switches between B = N·I / (R_m·A) and I = B·A·R_m / N.
        var circuit = new MagneticCircuit(200, 1e-4, 0.1, 2000, 0.5e-3);

        AssertRelative(fluxDensity, circuit.FluxDensityTesla(circuit.CurrentForFluxDensity(fluxDensity)), 1e-12);
    }

    [Fact]
    public void ZeroCurrentGivesNoFluxEnergyOrForce()
    {
        var circuit = new MagneticCircuit(200, 1e-4, 0.1, 2000, 0.5e-3);

        Assert.Equal(0, circuit.FluxDensityTesla(0));
        Assert.Equal(0, circuit.EnergyJoule(0));
        Assert.Equal(0, circuit.HoldingForceNewton(0));
    }

    [Fact]
    public void ANegativeCurrentReversesTheFluxButNotTheForce()
    {
        var circuit = new MagneticCircuit(200, 1e-4, 0.1, 2000, 0.5e-3);
        double fluxDensity = circuit.FluxDensityTesla(-1);

        Assert.Equal(-circuit.FluxDensityTesla(1), fluxDensity);
        Assert.Equal(circuit.HoldingForceNewton(-fluxDensity), circuit.HoldingForceNewton(fluxDensity));
        Assert.Equal(circuit.EnergyJoule(1), circuit.EnergyJoule(-1));
    }

    [Fact]
    public void TheMagneticVoltagesAddUpToTheMagnetomotiveForce()
    {
        // Ampère's law around the core: H_core·l_Fe + H_gap·δ = N·I = 200 A.
        var circuit = new MagneticCircuit(200, 1e-4, 0.1, 2000, 0.5e-3);
        double fluxDensity = circuit.FluxDensityTesla(1);

        double sum = circuit.CoreFieldAmperePerMeter(fluxDensity) * 0.1 + circuit.GapFieldAmperePerMeter(fluxDensity) * 0.5e-3;

        Assert.Equal(200, sum, 1e-9);
    }

    [Fact]
    public void TheGapEnergyIsTheEnergyDensityTimesTheGapVolume()
    {
        // W_gap = B² / (2µ₀) · A·δ must equal the gap share of W = ½·L·I².
        var circuit = new MagneticCircuit(200, 1e-4, 0.1, 2000, 0.5e-3);
        double fluxDensity = circuit.FluxDensityTesla(1);
        double gapEnergy = fluxDensity * fluxDensity / (2 * Mu0) * 1e-4 * 0.5e-3;

        AssertRelative(circuit.GapEnergyShare * circuit.EnergyJoule(1), gapEnergy, 1e-12);
        AssertRelative(10 / 11.0, circuit.GapEnergyShare, 1e-12);
    }

    [Fact]
    public void ACoreWithoutGapKeepsItsPermeability()
    {
        // δ = 0: µ_e = µr, the gap holds no energy and L = µ₀·µr·N²·A / l_Fe, the same as the closed core of the inductor card.
        var circuit = new MagneticCircuit(50, 20e-6, 0.04, 2000, 0);

        Assert.Equal(0, circuit.GapReluctance);
        Assert.Equal(0, circuit.GapEnergyShare);
        AssertRelative(2000, circuit.EffectivePermeability, 1e-12);
        AssertRelative(InductorGeometry.ClosedCorePerTurnSquared(20e-6, 0.04, 2000) * 2500, circuit.InductanceHenry, 1e-12);
    }

    [Fact]
    public void AGapWithoutCorePathHoldsAllTheEnergy()
    {
        // l_Fe = 0: only the gap is left, so L = µ₀·N²·A / δ and the gap share is 100 %.
        var circuit = new MagneticCircuit(100, 1e-4, 0, 2000, 1e-3);

        Assert.Equal(0, circuit.CoreReluctance);
        Assert.Equal(1, circuit.GapEnergyShare);
        AssertRelative(Mu0 * 10000 * 1e-4 / 1e-3, circuit.InductanceHenry, 1e-12);
    }

    [Fact]
    public void AnAirCoreWithoutGapIsAPlainReluctance()
    {
        // µr = 1 and δ = 0: µ_e = 1 and B = µ₀·N·I / l_Fe, the long solenoid of the magnetic field card.
        var circuit = new MagneticCircuit(100, 1e-4, 0.05, 1, 0);

        AssertRelative(1, circuit.EffectivePermeability, 1e-12);
        AssertRelative(MagneticField.FluxDensityTesla(MagneticField.LongSolenoid(1, 100, 0.05), 1), circuit.FluxDensityTesla(1), 1e-12);
    }

    [Fact]
    public void ACircuitWithoutCorePathAndGapThrows()
    {
        // Both lengths zero give R_m = 0 and an infinite inductance.
        Assert.Throws<ArgumentOutOfRangeException>(() => new MagneticCircuit(100, 1e-4, 0, 2000, 0));
    }

    [Fact]
    public void ACircuitWithInvalidValuesThrows()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new MagneticCircuit(0, 1e-4, 0.1, 2000, 1e-3));
        Assert.Throws<ArgumentOutOfRangeException>(() => new MagneticCircuit(100, 0, 0.1, 2000, 1e-3));
        Assert.Throws<ArgumentOutOfRangeException>(() => new MagneticCircuit(100, 1e-4, -0.1, 2000, 1e-3));
        Assert.Throws<ArgumentOutOfRangeException>(() => new MagneticCircuit(100, 1e-4, 0.1, 0, 1e-3));
        Assert.Throws<ArgumentOutOfRangeException>(() => new MagneticCircuit(100, 1e-4, 0.1, 2000, -1e-3));
        Assert.Throws<ArgumentOutOfRangeException>(() => new MagneticCircuit(100, 1e-4, 0.1, 2000, double.NaN));
    }

    [Fact]
    public void ANotFiniteCurrentOrFluxDensityThrows()
    {
        var circuit = new MagneticCircuit(200, 1e-4, 0.1, 2000, 0.5e-3);

        Assert.Throws<ArgumentOutOfRangeException>(() => circuit.FluxDensityTesla(double.NaN));
        Assert.Throws<ArgumentOutOfRangeException>(() => circuit.CurrentForFluxDensity(double.PositiveInfinity));
    }

    // Induction: winding in AC flux and turns for a voltage

    [Fact]
    public void TheTransformerFactorIsPiTimesRootTwo()
    {
        // 2π/√2 = π·√2 = 4.44288.
        Assert.Equal(Math.PI * Math.Sqrt(2), Induction.TransformerFactor, 1e-14);
        Assert.Equal(4.44288, Induction.TransformerFactor, 1e-5);
    }

    [Fact]
    public void TheTurnsForAVoltageGiveTheVoltageBack()
    {
        // 230 V, 50 Hz, 1.2 T, 10 cm²: N = 230 / (4.44288 · 50 · 1.2 · 0.001) = 862.81 turns, not yet rounded.
        double turns = Induction.TurnsForRmsVolt(230, 50, 1.2, 1e-3);

        Assert.Equal(862.81, turns, 0.01);
        Assert.Equal(230, Induction.TransformerFactor * 50 * turns * 1.2 * 1e-3, 1e-9);
    }

    [Fact]
    public void SixtyHertzNeedsFewerTurnsThanFifty()
    {
        // N is inversely proportional to f, so 60 Hz needs 5/6 of the turns for 50 Hz.
        double fifty = Induction.TurnsForRmsVolt(230, 50, 1.2, 1e-3);

        Assert.Equal(fifty * 5 / 6, Induction.TurnsForRmsVolt(230, 60, 1.2, 1e-3), 1e-9);
    }

    [Fact]
    public void TheTransformerEquationRejectsMissingValues()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => Induction.SinusoidalFluxRmsVolt(0, 500, 1.2, 1e-3));
        Assert.Throws<ArgumentOutOfRangeException>(() => Induction.SinusoidalFluxRmsVolt(50, 0, 1.2, 1e-3));
        Assert.Throws<ArgumentOutOfRangeException>(() => Induction.SinusoidalFluxRmsVolt(50, 500, 0, 1e-3));
        Assert.Throws<ArgumentOutOfRangeException>(() => Induction.SinusoidalFluxRmsVolt(50, 500, 1.2, 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => Induction.TurnsForRmsVolt(0, 50, 1.2, 1e-3));
        Assert.Throws<ArgumentOutOfRangeException>(() => Induction.TurnsForRmsVolt(230, 50, -1.2, 1e-3));
    }

    [Fact]
    public void AnInducedVoltageThatOverflowsThrows()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => Induction.SinusoidalFluxRmsVolt(1e300, 1_000_000, 1e10, 1e10));
    }

    // Induction: moving conductor

    [Fact]
    public void AMovingConductorKeepsTheSignOfItsSpeed()
    {
        // u = B·l·v = 1 T · 0.5 m · 10 m/s = 5 V, and the opposite direction gives −5 V.
        Assert.Equal(5, Induction.MovingConductorVolt(1, 0.5, 10), 1e-12);
        Assert.Equal(-5, Induction.MovingConductorVolt(1, 0.5, -10), 1e-12);
        Assert.Equal(-5, Induction.MovingConductorVolt(-1, 0.5, 10), 1e-12);
        Assert.Equal(0, Induction.MovingConductorVolt(0, 0.5, 10));
        Assert.Equal(0, Induction.MovingConductorVolt(1, 0.5, 0));
    }

    [Fact]
    public void AMovingConductorWithoutLengthThrows()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => Induction.MovingConductorVolt(1, 0, 10));
        Assert.Throws<ArgumentOutOfRangeException>(() => Induction.MovingConductorVolt(double.NaN, 0.5, 10));
        Assert.Throws<ArgumentOutOfRangeException>(() => Induction.MovingConductorVolt(1e200, 1e200, 1e200));
    }

    // Induction: rotating coil

    [Fact]
    public void ARotatingCoilAtThreeThousandPerMinuteRunsAtFiftyHertz()
    {
        // ω = 2π · 3000 / 60 = 314.16 1/s. 500 turns, 1.2 T, 10 cm²: û = 500 · 1.2 · 0.001 · 314.16 = 188.50 V.
        Assert.Equal(188.496, Induction.RotatingCoilPeakVolt(500, 1.2, 1e-3, 3000), 0.001);
    }

    [Fact]
    public void ARotatingCoilNeedsPositiveValues()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => Induction.RotatingCoilPeakVolt(0, 1, 1e-3, 3000));
        Assert.Throws<ArgumentOutOfRangeException>(() => Induction.RotatingCoilPeakVolt(10, 0, 1e-3, 3000));
        Assert.Throws<ArgumentOutOfRangeException>(() => Induction.RotatingCoilPeakVolt(10, 1, 0, 3000));
        Assert.Throws<ArgumentOutOfRangeException>(() => Induction.RotatingCoilPeakVolt(10, 1, 1e-3, 0));
    }

    // Induction: linear flux change

    [Fact]
    public void ALinearFluxChangeGivesTheMeanVoltage()
    {
        // u = N·A·ΔB / Δt = 500 · 0.001 m² · 1.2 T / 10 ms = 60 V. A falling flux gives −60 V.
        Assert.Equal(60, Induction.FluxChangeVolt(500, 1e-3, 1.2, 0.01), 1e-9);
        Assert.Equal(-60, Induction.FluxChangeVolt(500, 1e-3, -1.2, 0.01), 1e-9);
        Assert.Equal(0, Induction.FluxChangeVolt(500, 1e-3, 0, 0.01));
    }

    [Fact]
    public void AVeryFastFluxChangeGivesAHighVoltage()
    {
        // The same ΔΦ in 1 µs instead of 10 ms gives 10⁴ times the voltage: 600 kV.
        Assert.Equal(600e3, Induction.FluxChangeVolt(500, 1e-3, 1.2, 1e-6), 1e-6);
    }

    [Fact]
    public void AFluxChangeWithoutDurationThrows()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => Induction.FluxChangeVolt(500, 1e-3, 1.2, 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => Induction.FluxChangeVolt(0, 1e-3, 1.2, 0.01));
        Assert.Throws<ArgumentOutOfRangeException>(() => Induction.FluxChangeVolt(500, 0, 1.2, 0.01));
    }

    // Induction: force on a conductor

    [Fact]
    public void TheForceOnAConductorKeepsTheSignOfItsCurrent()
    {
        // F = B·I·l = 1.2 T · 100 A · 0.5 m = 60 N.
        Assert.Equal(60, Induction.ConductorForceNewton(1.2, 100, 0.5), 1e-9);
        Assert.Equal(-60, Induction.ConductorForceNewton(1.2, -100, 0.5), 1e-9);
        Assert.Equal(0, Induction.ConductorForceNewton(1.2, 0, 0.5));
    }

    [Fact]
    public void TheForceOnAConductorWithoutLengthThrows()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => Induction.ConductorForceNewton(1.2, 100, 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => Induction.ConductorForceNewton(1.2, double.NaN, 0.5));
    }

    // Induction: the angle α of the moving conductor and of the force

    [Fact]
    public void ThirtyDegreesHalveTheVoltageAndTheForce()
    {
        // sin 30° = 0.5: u = 1 T · 0.5 m · 10 m/s · 0.5 = 2.5 V and F = 1.2 T · 100 A · 0.5 m · 0.5 = 30 N.
        Assert.Equal(2.5, Induction.MovingConductorVolt(1, 0.5, 10, 30), 1e-12);
        Assert.Equal(30, Induction.ConductorForceNewton(1.2, 100, 0.5, 30), 1e-12);
    }

    [Fact]
    public void NinetyDegreesIsTheDefaultExactly()
    {
        Assert.Equal(Induction.MovingConductorVolt(1, 0.5, 10), Induction.MovingConductorVolt(1, 0.5, 10, 90));
        Assert.Equal(Induction.ConductorForceNewton(1.2, 100, 0.5), Induction.ConductorForceNewton(1.2, 100, 0.5, 90));
    }

    [Theory]
    [InlineData(0.0)]
    [InlineData(180.0)]
    public void AMotionOrConductorAlongTheFluxGivesNothing(double angle)
    {
        // sin 0° = sin 180° = 0 exactly, so no rounding residue like sin(π) = 1.2·10⁻¹⁶ is left.
        Assert.Equal(0, Induction.MovingConductorVolt(1, 0.5, 10, angle));
        Assert.Equal(0, Induction.ConductorForceNewton(1.2, 100, 0.5, angle));
    }

    [Fact]
    public void AnObtuseAngleGivesTheSameAsItsSupplement()
    {
        // sin 150° = sin 30° = 0.5.
        Assert.Equal(Induction.MovingConductorVolt(1, 0.5, 10, 30), Induction.MovingConductorVolt(1, 0.5, 10, 150), 1e-12);
    }

    [Theory]
    [InlineData(-1.0)]
    [InlineData(180.1)]
    [InlineData(double.NaN)]
    public void AnAngleOutsideZeroTo180DegreesThrows(double angle)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => Induction.MovingConductorVolt(1, 0.5, 10, angle));
        Assert.Throws<ArgumentOutOfRangeException>(() => Induction.ConductorForceNewton(1.2, 100, 0.5, angle));
    }
}

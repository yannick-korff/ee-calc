namespace EeCalc.Core;

/// <summary>
/// The capacitance of an arrangement and its electric field per volt, so the field for any voltage is E = U · field per volt.
/// </summary>
/// <param name="MaximumFieldPerVolt">The highest field strength per volt, in 1/m: at the plates, at the inner conductor
/// or at the inner sphere. For two layers, the higher one of the two.</param>
/// <param name="MinimumFieldPerVolt">The lowest field strength per volt, at the outer electrode. For two layers, the lower
/// one of the two. The same as the maximum for a plate capacitor with one dielectric, and zero for a single sphere.</param>
/// <param name="RelativePermittivityAtMaximum">The εr where the field is highest, for the energy density there.</param>
public readonly record struct CapacitorField(
    double CapacitanceFarad,
    double MaximumFieldPerVolt,
    double MinimumFieldPerVolt,
    double RelativePermittivityAtMaximum);

/// <summary>
/// Capacitance and field strength of the common electrode arrangements, from Gauss's law.
/// All lengths are in meters. Edge effects are neglected, so the plates must be large compared to their gap.
/// </summary>
public static class CapacitorGeometry
{
    private const double Epsilon0 = PhysicalConstants.VacuumPermittivity;

    /// <summary>
    /// Plate capacitor: C = ε₀·εr·A / d, E = U / d.
    /// </summary>
    public static CapacitorField Plate(double areaSquareMeter, double gapMeter, double relativePermittivity)
    {
        Guard.Positive(areaSquareMeter);
        Guard.Positive(gapMeter);
        GuardPermittivity(relativePermittivity);

        double capacitance = Epsilon0 * relativePermittivity * areaSquareMeter / gapMeter;
        return Checked(new CapacitorField(capacitance, 1 / gapMeter, 1 / gapMeter, relativePermittivity));
    }

    /// <summary>
    /// Plate capacitor with two dielectric layers in series, for example an insulation foil with an air gap.
    /// The electric flux density D is the same in both layers, so E_k = U / (εr_k · (d₁/εr₁ + d₂/εr₂)).
    /// This gives the layer with the lower εr the higher field.
    /// </summary>
    public static CapacitorField TwoLayerPlate(
        double areaSquareMeter, double firstGapMeter, double firstPermittivity, double secondGapMeter, double secondPermittivity)
    {
        Guard.Positive(areaSquareMeter);
        Guard.Positive(firstGapMeter);
        Guard.Positive(secondGapMeter);
        GuardPermittivity(firstPermittivity);
        GuardPermittivity(secondPermittivity);

        double effectiveGap = firstGapMeter / firstPermittivity + secondGapMeter / secondPermittivity;
        double capacitance = Epsilon0 * areaSquareMeter / effectiveGap;
        double firstField = 1 / (firstPermittivity * effectiveGap);
        double secondField = 1 / (secondPermittivity * effectiveGap);

        return firstField >= secondField
            ? Checked(new CapacitorField(capacitance, firstField, secondField, firstPermittivity))
            : Checked(new CapacitorField(capacitance, secondField, firstField, secondPermittivity));
    }

    /// <summary>
    /// The field in each of the two layers per volt, in the order of the layers.
    /// </summary>
    public static (double FirstPerVolt, double SecondPerVolt) TwoLayerFields(
        double firstGapMeter, double firstPermittivity, double secondGapMeter, double secondPermittivity)
    {
        double effectiveGap = firstGapMeter / firstPermittivity + secondGapMeter / secondPermittivity;
        return (1 / (firstPermittivity * effectiveGap), 1 / (secondPermittivity * effectiveGap));
    }

    /// <summary>
    /// Coaxial cylinders, for example a cable: C = 2π·ε₀·εr·l / ln(r_a/r_i), E(r) = U / (r·ln(r_a/r_i)).
    /// The field is highest at the inner conductor.
    /// </summary>
    public static CapacitorField Coaxial(double innerRadiusMeter, double outerRadiusMeter, double lengthMeter, double relativePermittivity)
    {
        GuardRadii(innerRadiusMeter, outerRadiusMeter);
        Guard.Positive(lengthMeter);
        GuardPermittivity(relativePermittivity);

        double logarithm = Math.Log(outerRadiusMeter / innerRadiusMeter);
        double capacitance = 2 * Math.PI * Epsilon0 * relativePermittivity * lengthMeter / logarithm;

        return Checked(new CapacitorField(
            capacitance, 1 / (innerRadiusMeter * logarithm), 1 / (outerRadiusMeter * logarithm), relativePermittivity));
    }

    /// <summary>
    /// Concentric spheres: C = 4π·ε₀·εr·r_i·r_a / (r_a − r_i), E(r) = U·r_i·r_a / ((r_a − r_i)·r²).
    /// Without an outer sphere (null), it is a single sphere against a far-away ground: C = 4π·ε₀·εr·r_i, E = U / r_i.
    /// </summary>
    public static CapacitorField Sphere(double innerRadiusMeter, double? outerRadiusMeter, double relativePermittivity)
    {
        Guard.Positive(innerRadiusMeter);
        GuardPermittivity(relativePermittivity);

        if (outerRadiusMeter is not double outer)
        {
            double isolated = 4 * Math.PI * Epsilon0 * relativePermittivity * innerRadiusMeter;
            return Checked(new CapacitorField(isolated, 1 / innerRadiusMeter, 0, relativePermittivity));
        }

        GuardRadii(innerRadiusMeter, outer);

        double capacitance = 4 * Math.PI * Epsilon0 * relativePermittivity * innerRadiusMeter * outer / (outer - innerRadiusMeter);
        double factor = innerRadiusMeter * outer / (outer - innerRadiusMeter);

        return Checked(new CapacitorField(
            capacitance, factor / (innerRadiusMeter * innerRadiusMeter), factor / (outer * outer), relativePermittivity));
    }

    /// <summary>
    /// The energy density w = ½·ε₀·εr·E² in J/m³.
    /// </summary>
    public static double EnergyDensity(double fieldVoltPerMeter, double relativePermittivity)
    {
        return 0.5 * Epsilon0 * relativePermittivity * fieldVoltPerMeter * fieldVoltPerMeter;
    }

    private static void GuardPermittivity(double relativePermittivity)
    {
        if (!double.IsFinite(relativePermittivity) || relativePermittivity < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(relativePermittivity), relativePermittivity, "εr must be at least 1.");
        }
    }

    private static void GuardRadii(double inner, double outer)
    {
        Guard.Positive(inner);
        Guard.Positive(outer);

        if (outer <= inner)
        {
            throw new ArgumentException("The outer radius must be larger than the inner radius.");
        }
    }

    private static CapacitorField Checked(CapacitorField field)
    {
        Guard.Positive(field.CapacitanceFarad);
        Guard.Positive(field.MaximumFieldPerVolt);
        Guard.NotNegative(field.MinimumFieldPerVolt);

        return field;
    }
}

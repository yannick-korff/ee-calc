namespace EeCalc.Core;

/// <summary>
/// The magnetic field strength H of simple current paths, from Ampère's law and the Biot–Savart law.
/// The flux density follows as B = µ₀·µr·H. All lengths are in meters.
/// </summary>
public static class MagneticField
{
    private const double Mu0 = PhysicalConstants.VacuumPermeability;

    /// <summary>
    /// A long straight conductor: H = I / (2π·r) outside. Inside a round conductor with the radius R and
    /// uniform current, H = I·r / (2π·R²), so H is highest at its surface.
    /// </summary>
    public static double StraightConductor(double currentAmpere, double distanceMeter, double? conductorRadiusMeter = null)
    {
        Guard.Finite(currentAmpere);
        Guard.Positive(distanceMeter);

        if (conductorRadiusMeter is double radius)
        {
            Guard.Positive(radius);

            if (distanceMeter < radius)
            {
                return currentAmpere * distanceMeter / (2 * Math.PI * radius * radius);
            }
        }

        return currentAmpere / (2 * Math.PI * distanceMeter);
    }

    /// <summary>
    /// The force per length between two long parallel conductors: F' = µ₀·I₁·I₂ / (2π·a).
    /// Positive means attraction (currents in the same direction). 1 A in both at 1 m gives 2·10⁻⁷ N/m,
    /// the old definition of the ampere.
    /// </summary>
    public static double ForcePerLengthBetweenConductors(double firstAmpere, double secondAmpere, double distanceMeter)
    {
        Guard.Finite(firstAmpere);
        Guard.Finite(secondAmpere);
        Guard.Positive(distanceMeter);

        return Mu0 * firstAmpere * secondAmpere / (2 * Math.PI * distanceMeter);
    }

    /// <summary>
    /// A circular loop with N turns and the radius R, on its axis at the distance x from the center:
    /// H = N·I·R² / (2·√(R² + x²)³). In the center (x = 0), H = N·I / (2R).
    /// </summary>
    public static double CircularLoop(double currentAmpere, int turns, double radiusMeter, double axialDistanceMeter)
    {
        Guard.Finite(currentAmpere);
        GuardTurns(turns);
        Guard.Positive(radiusMeter);
        Guard.NotNegative(axialDistanceMeter);

        double squareSum = radiusMeter * radiusMeter + axialDistanceMeter * axialDistanceMeter;
        return turns * currentAmpere * radiusMeter * radiusMeter / (2 * Math.Pow(squareSum, 1.5));
    }

    /// <summary>
    /// Inside a long solenoid, far from its ends: H = N·I / l. For a solenoid that is not much longer than wide,
    /// <see cref="SolenoidCenter"/> gives the exact field in its centre.
    /// </summary>
    public static double LongSolenoid(double currentAmpere, int turns, double lengthMeter)
    {
        Guard.Finite(currentAmpere);
        GuardTurns(turns);
        Guard.Positive(lengthMeter);

        return turns * currentAmpere / lengthMeter;
    }

    /// <summary>
    /// In the centre of a single-layer solenoid of the length l and the diameter D: H = N·I / √(l² + D²).
    /// The loops along the length add up to H = N·I / (2l) · (cos θ₁ + cos θ₂) with cos θ = (l/2) / √(l²/4 + D²/4).
    /// It becomes N·I / l for l ≫ D and is 29 % lower for l = D.
    /// </summary>
    public static double SolenoidCenter(double currentAmpere, int turns, double lengthMeter, double diameterMeter)
    {
        Guard.Finite(currentAmpere);
        GuardTurns(turns);
        Guard.Positive(lengthMeter);
        Guard.Positive(diameterMeter);

        // Hypot avoids an overflow of l² + D² for very large lengths.
        return turns * currentAmpere / double.Hypot(lengthMeter, diameterMeter);
    }

    /// <summary>
    /// Inside a toroid at the radius r: H = N·I / (2π·r).
    /// </summary>
    public static double Toroid(double currentAmpere, int turns, double radiusMeter)
    {
        Guard.Finite(currentAmpere);
        GuardTurns(turns);
        Guard.Positive(radiusMeter);

        return turns * currentAmpere / (2 * Math.PI * radiusMeter);
    }

    public static double FluxDensityTesla(double fieldAmperePerMeter, double relativePermeability)
    {
        Guard.Finite(fieldAmperePerMeter);
        Guard.Positive(relativePermeability);

        return Mu0 * relativePermeability * fieldAmperePerMeter;
    }

    internal static void GuardTurns(int turns)
    {
        if (turns < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(turns), turns, "There must be at least one turn.");
        }
    }
}

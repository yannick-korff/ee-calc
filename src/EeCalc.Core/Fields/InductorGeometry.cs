namespace EeCalc.Core;

/// <summary>
/// The inductance of common coil shapes. All of them are proportional to N², so each shape gives the inductance of a
/// single turn, L₁, and L = L₁·N². All lengths are in meters.
/// </summary>
public static class InductorGeometry
{
    private const double Mu0 = PhysicalConstants.VacuumPermeability;

    /// <summary>
    /// A single-layer air coil after Wheeler (Proc. IRE, 1928): L = µ₀·π·r²·N² / (l + 0.9·r), with the radius r
    /// to the middle of the wire and the winding length l. Accurate to about 1 % for l &gt; 0.8·r.
    /// For a long coil it becomes the textbook formula L = µ₀·N²·A / l.
    /// </summary>
    public static double AirCoilPerTurnSquared(double diameterMeter, double lengthMeter)
    {
        Guard.Positive(diameterMeter);
        Guard.Positive(lengthMeter);

        double radius = diameterMeter / 2;
        return Checked(Mu0 * Math.PI * radius * radius / (lengthMeter + 0.9 * radius));
    }

    /// <summary>
    /// A toroid with a rectangular cross-section of the height h between the radii r_i and r_a:
    /// L = µ₀·µr·N²·h·ln(r_a/r_i) / (2π). The field is inside the core only, so the formula is exact.
    /// </summary>
    public static double ToroidPerTurnSquared(double innerRadiusMeter, double outerRadiusMeter, double heightMeter, double relativePermeability)
    {
        Guard.Positive(innerRadiusMeter);
        Guard.Positive(heightMeter);
        Guard.Positive(relativePermeability);

        if (!(outerRadiusMeter > innerRadiusMeter) || !double.IsFinite(outerRadiusMeter))
        {
            throw new ArgumentException("The outer radius must be larger than the inner radius.");
        }

        return Checked(Mu0 * relativePermeability * heightMeter * Math.Log(outerRadiusMeter / innerRadiusMeter) / (2 * Math.PI));
    }

    /// <summary>
    /// A toroid with a round cross-section between the radii r_i and r_a, so with the mean radius R = (r_a + r_i)/2 and
    /// the section radius a = (r_a − r_i)/2: L = µ₀·µr·N²·(R − √(R² − a²)). As R² − a² = r_i·r_a, this is the same as
    /// µ₀·µr·N²·(√r_a − √r_i)² / 2, which keeps its precision for a thin ring.
    /// </summary>
    public static double RoundToroidPerTurnSquared(double innerRadiusMeter, double outerRadiusMeter, double relativePermeability)
    {
        Guard.Positive(innerRadiusMeter);
        Guard.Positive(relativePermeability);

        if (!(outerRadiusMeter > innerRadiusMeter) || !double.IsFinite(outerRadiusMeter))
        {
            throw new ArgumentException("The outer radius must be larger than the inner radius.");
        }

        double rootDifference = Math.Sqrt(outerRadiusMeter) - Math.Sqrt(innerRadiusMeter);
        return Checked(Mu0 * relativePermeability * rootDifference * rootDifference / 2);
    }

    /// <summary>
    /// A closed core without an air gap: L = µ₀·µr·N²·A / l_m, with the mean magnetic path length l_m.
    /// </summary>
    public static double ClosedCorePerTurnSquared(double crossSectionSquareMeter, double pathLengthMeter, double relativePermeability)
    {
        Guard.Positive(crossSectionSquareMeter);
        Guard.Positive(pathLengthMeter);
        Guard.Positive(relativePermeability);

        return Checked(Mu0 * relativePermeability * crossSectionSquareMeter / pathLengthMeter);
    }

    /// <summary>
    /// A ferrite core from its data sheet: L = A_L·N², with A_L in H per turn².
    /// </summary>
    public static double FromInductanceFactor(double inductanceFactorHenry)
    {
        Guard.Positive(inductanceFactorHenry);
        return inductanceFactorHenry;
    }

    /// <summary>
    /// A straight round wire alone, for example a lead or a jumper: L = µ₀·l / (2π) · (ln(2l/r) − 3/4)
    /// (Rosa, 1908), with uniform current, so for low frequencies, and for l much larger than r.
    /// </summary>
    public static double StraightWire(double lengthMeter, double diameterMeter)
    {
        Guard.Positive(lengthMeter);
        Guard.Positive(diameterMeter);

        double radius = diameterMeter / 2;
        double logarithmTerm = Math.Log(2 * lengthMeter / radius) - 0.75;

        if (!(logarithmTerm > 0))
        {
            throw new ArgumentException("The wire must be much longer than its diameter.");
        }

        return Checked(Mu0 * lengthMeter / (2 * Math.PI) * logarithmTerm);
    }

    /// <summary>
    /// The turns for the wanted inductance, N = √(L / L₁), not yet rounded to a whole number.
    /// </summary>
    public static double ExactTurnsFor(double inductanceHenry, double perTurnSquaredHenry)
    {
        Guard.Positive(inductanceHenry);
        Guard.Positive(perTurnSquaredHenry);

        return Math.Sqrt(inductanceHenry / perTurnSquaredHenry);
    }

    private static double Checked(double inductance)
    {
        Guard.Positive(inductance);
        return inductance;
    }
}

namespace EeCalc.Core;

/// <summary>
/// The natural constants of the field formulas in SI units.
/// </summary>
public static class PhysicalConstants
{
    /// <summary>
    /// The speed of light in vacuum in m/s. The value is exact by definition of the metre.
    /// </summary>
    public const double SpeedOfLight = 299_792_458;

    /// <summary>
    /// The vacuum permittivity ε₀ in F/m (CODATA 2022).
    /// </summary>
    public const double VacuumPermittivity = 8.8541878188e-12;

    /// <summary>
    /// The vacuum permeability µ₀ in H/m (CODATA 2022). Since the SI revision of 2019 it is a measured value.
    /// It differs from the old exact value 4π·10⁻⁷ H/m by less than one part in a billion.
    /// </summary>
    public const double VacuumPermeability = 1.25663706127e-6;
}

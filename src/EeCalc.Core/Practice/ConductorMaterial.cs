namespace EeCalc.Core;

/// <summary>
/// A conductor material with its resistivity at 20 °C and its temperature coefficient at 20 °C.
/// </summary>
/// <remarks>
/// The resistivity is given in Ω·mm²/m, as in cable tables: 1 Ω·mm²/m = 10⁻⁶ Ω·m.
/// Copper is annealed copper after IEC 60028 (1/58 Ω·mm²/m, 0.00393 1/K), and aluminium is the
/// hard-drawn wire of IEC 60889 (0.028264 Ω·mm²/m, 0.00403 1/K).
/// </remarks>
public sealed record ConductorMaterial(string Name, double ResistivityOhmSquareMillimeterPerMeter, double TemperatureCoefficientPerKelvin)
{
    public const double ReferenceCelsius = 20;

    public static ConductorMaterial Copper { get; } = new("Copper", 1.0 / 58, 0.00393);

    public static ConductorMaterial Aluminium { get; } = new("Aluminium", 0.028264, 0.00403);

    /// <summary>
    /// ρ(θ) = ρ₂₀·(1 + α₂₀·(θ − 20 °C)). The linear model holds from about −50 °C to 200 °C.
    /// </summary>
    public double ResistivityAt(double temperatureCelsius)
    {
        Guard.Finite(temperatureCelsius);

        double resistivity = ResistivityOhmSquareMillimeterPerMeter
            * (1 + TemperatureCoefficientPerKelvin * (temperatureCelsius - ReferenceCelsius));

        if (!(resistivity > 0))
        {
            throw new ArgumentOutOfRangeException(nameof(temperatureCelsius), temperatureCelsius, "The temperature is below the range of the linear model.");
        }

        return resistivity;
    }

    /// <summary>
    /// The temperature at which the linear model would reach zero resistance, measured from 0 °C, for example
    /// 234.5 for copper (1/α₂₀ − 20 K). IEC 60034-1 and IEC 60076-2 use 235 for copper and 225 for aluminium.
    /// </summary>
    public double InferredZeroResistanceCelsius => 1 / TemperatureCoefficientPerKelvin - ReferenceCelsius;
}

/// <summary>
/// The resistance of a conductor, R = ρ·l / A, and its change with temperature.
/// </summary>
public static class ConductorResistance
{
    public static double Ohm(ConductorMaterial material, double lengthMeter, double crossSectionSquareMillimeter, double temperatureCelsius)
    {
        Guard.Positive(lengthMeter);
        Guard.Positive(crossSectionSquareMillimeter);

        double resistance = material.ResistivityAt(temperatureCelsius) * lengthMeter / crossSectionSquareMillimeter;
        Guard.Positive(resistance);

        return resistance;
    }

    public static double CrossSectionFromDiameter(double diameterMillimeter)
    {
        Guard.Positive(diameterMillimeter);
        return Math.PI * diameterMillimeter * diameterMillimeter / 4;
    }

    public static double DiameterFromCrossSection(double crossSectionSquareMillimeter)
    {
        Guard.Positive(crossSectionSquareMillimeter);
        return Math.Sqrt(4 * crossSectionSquareMillimeter / Math.PI);
    }

    /// <summary>
    /// The temperature of a winding from its resistance, the "resistance method" of IEC 60034-1 and IEC 60076-2:
    /// θ₂ = (R₂/R₁)·(T₀ + θ₁) − T₀, with T₀ = 1/α₂₀ − 20 K of the material.
    /// </summary>
    public static double TemperatureFromResistance(ConductorMaterial material, double coldOhm, double coldCelsius, double hotOhm)
    {
        Guard.Positive(coldOhm);
        Guard.Finite(coldCelsius);
        Guard.Positive(hotOhm);

        double zeroCelsius = material.InferredZeroResistanceCelsius;

        if (coldCelsius <= -zeroCelsius)
        {
            throw new ArgumentOutOfRangeException(nameof(coldCelsius), coldCelsius, "The temperature is below the range of the linear model.");
        }

        return hotOhm / coldOhm * (zeroCelsius + coldCelsius) - zeroCelsius;
    }
}

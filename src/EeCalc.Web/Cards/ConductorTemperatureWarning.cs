namespace EeCalc.Web.Cards;

/// <summary>
/// The checks of a conductor temperature that the conductor, voltage drop and fault loop cards share.
/// All three use ρ(θ) = ρ₂₀·(1 + α₂₀·(θ − 20 °C)), so the limits and their words are written only once.
/// </summary>
public static class ConductorTemperatureWarning
{
    /// <summary>
    /// The range in which the linear model with α₂₀ is commonly used for copper and aluminium. Outside it, ρ(θ) bends away from the line.
    /// </summary>
    public const double LowestCelsius = -50;

    public const double HighestCelsius = 200;

    /// <summary>
    /// The error for a temperature at or below the point where the linear model gives ρ = 0, or null if it is above.
    /// The name says which temperature it is, for example "conductor temperature".
    /// </summary>
    public static string? ErrorFor(ConductorMaterial material, double celsius, string name)
    {
        double zeroCelsius = material.InferredZeroResistanceCelsius;

        return celsius <= -zeroCelsius
            ? $"The {name} must be above −{NumberFormatting.FormatInput(zeroCelsius)} °C, where the linear model gives ρ = 0."
            : null;
    }

    /// <summary>
    /// The warning for a temperature outside the range of the linear model, or null inside it.
    /// </summary>
    public static string? For(double celsius)
    {
        return celsius < LowestCelsius || celsius > HighestCelsius
            ? $"The temperature lies outside {Celsius(LowestCelsius)} to {Celsius(HighestCelsius)}, "
                + "where the linear model of ρ holds. So the resistance is only an estimate."
            : null;
    }

    /// <summary>
    /// A temperature with the typographic minus, as in all texts of the app.
    /// </summary>
    private static string Celsius(double celsius) => $"{NumberFormatting.FormatInput(celsius).Replace('-', '−')} °C";
}

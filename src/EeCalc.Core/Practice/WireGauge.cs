namespace EeCalc.Core;

/// <summary>
/// The American Wire Gauge (AWG) of solid round wire after ASTM B258.
/// </summary>
/// <remarks>
/// The diameter is d = 0.127 mm · 92^((36 − n)/39), so 36 AWG has 0.127 mm, 0000 AWG (4/0) has 0.46 inch, and three gauge
/// numbers down nearly double the cross-section. The gauges 0, 00, 000 and 0000 are written here as 0, −1, −2 and −3.
/// A stranded wire of the same gauge has about the same cross-section, but a larger outer diameter.
/// </remarks>
public static class WireGauge
{
    public const int Largest = -3;

    public const int Smallest = 40;

    private const double BaseMillimeter = 0.127;

    public static double DiameterMillimeter(int gauge)
    {
        CheckRange(gauge);
        return BaseMillimeter * Math.Pow(92, (36 - gauge) / 39.0);
    }

    public static double CrossSectionSquareMillimeter(int gauge)
    {
        return ConductorResistance.CrossSectionFromDiameter(DiameterMillimeter(gauge));
    }

    /// <summary>
    /// The gauge with the cross-section nearest to the given one, on a logarithmic scale.
    /// </summary>
    public static int Nearest(double squareMillimeter)
    {
        return (int)Math.Clamp(Math.Round(ContinuousGauge(squareMillimeter)), Largest, Smallest);
    }

    /// <summary>
    /// The thinnest gauge that still has at least the given cross-section, or null if even 0000 AWG is too thin.
    /// </summary>
    public static int? AtLeast(double squareMillimeter)
    {
        // The small tolerance lets an exact gauge area find its own gauge despite rounding.
        int gauge = (int)Math.Floor(ContinuousGauge(squareMillimeter) + 1e-9);

        if (gauge < Largest)
        {
            return null;
        }

        return Math.Min(gauge, Smallest);
    }

    /// <summary>
    /// The usual name: "10" for 10 AWG, "1/0" to "4/0" for the gauges 0 to 0000.
    /// </summary>
    public static string Name(int gauge)
    {
        CheckRange(gauge);
        return gauge > 0 ? gauge.ToString(System.Globalization.CultureInfo.InvariantCulture) : $"{1 - gauge}/0";
    }

    /// <summary>
    /// Reads "10", "1/0" to "4/0", or "0" to "0000".
    /// </summary>
    public static bool TryParse(string text, out int gauge)
    {
        gauge = 0;
        string trimmed = text.Trim();

        if (trimmed.Length >= 1 && trimmed.Length <= 4 && trimmed.All(character => character == '0'))
        {
            gauge = 1 - trimmed.Length;
            return true;
        }

        if (trimmed.Length == 3 && trimmed.EndsWith("/0", StringComparison.Ordinal) && trimmed[0] is >= '1' and <= '4')
        {
            gauge = 1 - (trimmed[0] - '0');
            return true;
        }

        return int.TryParse(trimmed, System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out gauge)
            && gauge >= 1 && gauge <= Smallest;
    }

    /// <summary>
    /// n = 36 − 39·log₉₂(d / 0.127 mm), the inverse of the diameter formula, not rounded.
    /// </summary>
    private static double ContinuousGauge(double squareMillimeter)
    {
        double diameter = ConductorResistance.DiameterFromCrossSection(squareMillimeter);
        return 36 - 39 * Math.Log(diameter / BaseMillimeter) / Math.Log(92);
    }

    private static void CheckRange(int gauge)
    {
        if (gauge < Largest || gauge > Smallest)
        {
            throw new ArgumentOutOfRangeException(nameof(gauge), gauge, "The gauge must lie between 0000 and 40 AWG.");
        }
    }
}

namespace EeCalc.Core;

/// <summary>
/// The E series of standard values for resistors, capacitors and inductors (IEC 60063): E6 with 20 %,
/// E12 with 10 %, E24 with 5 % and E96 with 1 % tolerance. Most capacitors and inductors come in E6 or E12.
/// </summary>
public enum ESeries
{
    E6,
    E12,
    E24,
    E96,
}

/// <summary>
/// Finds standard values of resistors, capacitors and inductors near a calculated value.
/// </summary>
/// <remarks>
/// The values of an E series are spaced evenly on a logarithmic scale, so "closest" means
/// the smallest ratio, not the smallest difference: 71 Ω is closer to 68 Ω than to 75 Ω.
/// The same values repeat in every decade, for example 4.7 Ω, 47 Ω and 470 Ω or 4.7 nF and 47 nF.
/// </remarks>
public static class StandardValue
{
    private static readonly double[] E6Values = [10, 15, 22, 33, 47, 68];

    private static readonly double[] E12Values = [10, 12, 15, 18, 22, 27, 33, 39, 47, 56, 68, 82];

    private static readonly double[] E24Values =
    [
        10, 11, 12, 13, 15, 16, 18, 20, 22, 24, 27, 30,
        33, 36, 39, 43, 47, 51, 56, 62, 68, 75, 82, 91,
    ];

    private static readonly double[] E96Values =
    [
        100, 102, 105, 107, 110, 113, 115, 118, 121, 124, 127, 130,
        133, 137, 140, 143, 147, 150, 154, 158, 162, 165, 169, 174,
        178, 182, 187, 191, 196, 200, 205, 210, 215, 221, 226, 232,
        237, 243, 249, 255, 261, 267, 274, 280, 287, 294, 301, 309,
        316, 324, 332, 340, 348, 357, 365, 374, 383, 392, 402, 412,
        422, 432, 442, 453, 464, 475, 487, 499, 511, 523, 536, 549,
        562, 576, 590, 604, 619, 634, 649, 665, 681, 698, 715, 732,
        750, 768, 787, 806, 825, 845, 866, 887, 909, 931, 953, 976,
    ];

    /// <summary>
    /// A value counts as a standard value if it differs by less than this ratio, so 4.7000000001 is 4.7.
    /// </summary>
    private const double Tolerance = 1e-9;

    public static double Nearest(double value, ESeries series)
    {
        Guard.Positive(value);

        return Candidates(value, series).MinBy(candidate => Math.Abs(Math.Log(candidate / value)));
    }

    /// <summary>
    /// The smallest standard value that is not below the value, for example 330 Ω for 312 Ω in E12.
    /// A series resistor chosen this way never lets more current flow than calculated.
    /// </summary>
    public static double NextAtOrAbove(double value, ESeries series)
    {
        Guard.Positive(value);

        return Candidates(value, series).Where(candidate => candidate >= value * (1 - Tolerance)).Min();
    }

    /// <summary>
    /// All standard values from <paramref name="lowest"/> to <paramref name="highest"/>, in ascending order.
    /// </summary>
    public static IReadOnlyList<double> Between(double lowest, double highest, ESeries series)
    {
        Guard.Positive(lowest);
        Guard.Positive(highest);

        double[] table = Table(series);
        var values = new List<double>();
        int firstDecade = (int)Math.Floor(Math.Log10(lowest / table[0])) - 1;
        int lastDecade = (int)Math.Ceiling(Math.Log10(highest / table[0])) + 1;

        for (int decade = firstDecade; decade <= lastDecade; decade++)
        {
            foreach (double mantissa in table)
            {
                double value = mantissa * Math.Pow(10, decade);

                if (value >= lowest * (1 - Tolerance) && value <= highest * (1 + Tolerance))
                {
                    values.Add(value);
                }
            }
        }

        return values;
    }

    /// <summary>
    /// The standard values of the decade around the value and the first value of the next decade,
    /// for example 100 to 820 and 1000 for 950 in E12.
    /// </summary>
    private static IEnumerable<double> Candidates(double value, ESeries series)
    {
        double[] table = Table(series);

        // The table holds one decade, for example 100 to 976 for E96. The factor moves it to the decade of the value.
        double decadeFactor = Math.Pow(10, Math.Floor(Math.Log10(value / table[0])));

        // Far below 1e-300 the factor underflows to zero, and near the largest double the next decade is infinite.
        if (!(decadeFactor > 0) || !double.IsFinite(decadeFactor * table[0] * 10))
        {
            throw new ArgumentOutOfRangeException(nameof(value), value, "The value is outside the range of the standard values.");
        }

        return table.Append(table[0] * 10).Select(mantissa => mantissa * decadeFactor);
    }

    private static double[] Table(ESeries series)
    {
        return series switch
        {
            ESeries.E6 => E6Values,
            ESeries.E12 => E12Values,
            ESeries.E24 => E24Values,
            _ => E96Values,
        };
    }
}

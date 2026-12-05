using System.Globalization;
using System.Numerics;

namespace EeCalc.Web.Inputs;

/// <summary>
/// Parses user input and formats results for display.
/// The user interface is in English, so results are always shown with a decimal point.
/// </summary>
public static class NumberFormatting
{
    private static readonly CultureInfo Invariant = CultureInfo.InvariantCulture;

    /// <summary>
    /// Parses a number. Both "1.5" and "1,5" are accepted, because a decimal comma
    /// is common in many countries. The typographic minus "−", as in the hints, works like "-".
    /// A number may end with an SI prefix or use the RKM code, as printed on parts: 10k, 4.7u, 4k7 (see <see cref="Prefixes"/>).
    /// </summary>
    /// <remarks>
    /// Inputs like "1e400" are too large for a double and would become infinity.
    /// They are rejected here, so no calculator has to check for infinity itself.
    /// Inputs like "1e-320" are rejected as well: they lie below the normal range of a double, where it keeps only a
    /// few digits, so a formula would give a wrong value or a division by a rounded zero.
    /// </remarks>
    public static bool TryParse(string? text, out double value)
    {
        value = double.NaN;

        if (string.IsNullOrWhiteSpace(text))
        {
            return false;
        }

        string normalizedText = text.Trim().Replace(',', '.').Replace('−', '-');

        if (!double.TryParse(normalizedText, NumberStyles.Float, Invariant, out value)
            && !TryParseWithPrefix(normalizedText, out value))
        {
            return false;
        }

        return double.IsFinite(value) && !IsTiny(value);
    }

    /// <summary>
    /// The SI prefixes a number may end with, and the letters of the RKM code (IEC 60062), where the letter
    /// stands in place of the decimal point: 4k7 = 4.7 k, 4R7 = 4.7, 2M2 = 2.2 M.
    /// </summary>
    /// <remarks>
    /// "m" is left out on purpose. In a length field, "5m" would read as 5 metres to many users and as 5 milli
    /// to others. A wrong factor of 1000 without any message is worse than the message for an unknown letter.
    /// "K" is accepted for kilo, because it is common on parts lists. Both µ signs (micro and Greek mu) and "u" stand for micro.
    /// </remarks>
    private static readonly Dictionary<char, double> Prefixes = new()
    {
        ['p'] = 1e-12,
        ['n'] = 1e-9,
        ['u'] = 1e-6,
        ['µ'] = 1e-6,
        ['μ'] = 1e-6,
        ['k'] = 1e3,
        ['K'] = 1e3,
        ['M'] = 1e6,
        ['G'] = 1e9,
        ['R'] = 1,
        ['r'] = 1,
    };

    /// <summary>
    /// Parses "10k", "4.7 µ", "-2.2n" and the RKM code "4k7". Exactly one prefix letter is allowed.
    /// In the RKM code, both sides of the letter are plain digits, so "4.7k7" is not a number.
    /// </summary>
    private static bool TryParseWithPrefix(string text, out double value)
    {
        value = double.NaN;

        int index = text.IndexOfAny([.. Prefixes.Keys]);

        if (index <= 0 || text.IndexOfAny([.. Prefixes.Keys], index + 1) >= 0)
        {
            return false;
        }

        string before = text[..index].TrimEnd();
        string after = text[(index + 1)..];
        double factor = Prefixes[text[index]];

        if (after.Length == 0)
        {
            if (!double.TryParse(before, NumberStyles.Float, Invariant, out double number))
            {
                return false;
            }

            value = number * factor;
            return true;
        }

        string integerPart = before.StartsWith('-') ? before[1..] : before;

        if (integerPart.Length == 0 || !integerPart.All(char.IsAsciiDigit) || !after.All(char.IsAsciiDigit))
        {
            return false;
        }

        value = double.Parse($"{before}.{after}", NumberStyles.Float, Invariant) * factor;
        return true;
    }

    /// <summary>
    /// A value that is not zero but so close to it that a double loses its precision (below 1e-300).
    /// </summary>
    public static bool IsTiny(double value) => value != 0 && Math.Abs(value) < 1e-300;

    public static bool TryParsePositive(string? text, out double value)
    {
        return TryParse(text, out value) && value > 0;
    }

    /// <summary>
    /// Formats a result. Logarithmic values are shown with two decimal places,
    /// linear values with up to six significant digits. Very large or very small
    /// linear values are shown in scientific notation, so they stay readable.
    /// </summary>
    public static string Format(double value, Scale scale)
    {
        // Some results are infinite by definition, for example the Q of a lossless circuit.
        if (double.IsPositiveInfinity(value))
        {
            return "∞";
        }

        // For example a level in dB of a quantity that is exactly zero.
        if (double.IsNegativeInfinity(value))
        {
            return "−∞";
        }

        if (scale == Scale.Logarithmic)
        {
            // Prevents "-0.00" for values that are just below zero.
            if (Math.Abs(value) < 0.005)
            {
                value = 0;
            }

            return WithMinus(value.ToString("0.00", Invariant));
        }

        // Rounded first, so 999999.7 is shown as "1.000E+6" in scientific notation and not as "1E+06" from G6.
        value = RoundToSignificantDigits(value);

        double magnitude = Math.Abs(value);
        if (magnitude == 0)
        {
            return "0";
        }

        if (magnitude >= 1e-3 && magnitude < 1e6)
        {
            return WithMinus(value.ToString("G6", Invariant));
        }

        return WithMinus(value.ToString("0.000E+0", Invariant));
    }

    /// <summary>
    /// Shown results use the typographic minus "−", as the hints do. TryParse reads it back, and the copy button
    /// turns it into "-" for spreadsheets. Input fields keep "-", because that is what people type.
    /// </summary>
    private static string WithMinus(string text) => text.Replace('-', '−');

    /// <summary>
    /// Formats a linear value with a metric prefix, so the number stays between 1 and 1000.
    /// For example, 0.1249 with the base unit "m" becomes "124.9" and "mm".
    /// </summary>
    public static (string Value, string Unit) FormatWithPrefix(double value, string baseUnit)
    {
        // Zero and infinity have no fitting prefix, so they are shown in the base unit ("0 Ω", "∞ Hz").
        if (value == 0)
        {
            return ("0", baseUnit);
        }

        if (double.IsPositiveInfinity(value))
        {
            return ("∞", baseUnit);
        }

        // Rounded first, so 0.9999996 V is shown as 1 V and not as 1000 mV.
        value = RoundToSignificantDigits(value);

        (double factor, string prefix) = ChoosePrefix(value, baseUnit);
        return (Format(value / factor, Scale.Linear), prefix + baseUnit);
    }

    /// <summary>
    /// Rounds to the six significant digits that the results show.
    /// </summary>
    private static double RoundToSignificantDigits(double value)
    {
        return double.Parse(value.ToString("G6", Invariant), Invariant);
    }

    /// <summary>
    /// A short text for a chart label, with a metric prefix and four significant digits, for example "223.6 mV".
    /// A chart is only read roughly, and the table next to it has the exact value.
    /// </summary>
    public static string FormatShort(double value, string baseUnit)
    {
        if (value == 0 || double.IsInfinity(value))
        {
            (string text, string unit) = FormatWithPrefix(value, baseUnit);
            return $"{text} {unit}";
        }

        // Rounded first, so 0.99996 V is labeled 1 V and not 1000 mV.
        value = double.Parse(value.ToString("G4", Invariant), Invariant);

        (double factor, string prefix) = ChoosePrefix(value, baseUnit);
        return $"{WithMinus((value / factor).ToString("G4", Invariant))} {prefix}{baseUnit}";
    }

    /// <summary>
    /// The metric prefix that keeps the number between 1 and 1000. Below 1 pico, the smallest prefix is used.
    /// A capacitance from 1 mF to 1 F stays in µF, for example 4700 µF, because capacitors are labelled that way.
    /// </summary>
    public static (double Factor, string Prefix) ChoosePrefix(double value, string baseUnit = "")
    {
        (double Factor, string Prefix)[] prefixes =
        [
            (1e9, "G"), (1e6, "M"), (1e3, "k"), (1, ""), (1e-3, "m"), (1e-6, "µ"), (1e-9, "n"), (1e-12, "p"),
        ];

        foreach ((double factor, string prefix) in prefixes)
        {
            if (Math.Abs(value) >= factor)
            {
                return factor == 1e-3 && baseUnit == "F" ? (1e-6, "µ") : (factor, prefix);
            }
        }

        return (1e-12, "p");
    }

    /// <summary>
    /// Formats a complex value in cartesian form with one metric prefix for both parts,
    /// for example 3000 + j4000 Ω as "3 + j4" and "kΩ". The prefix follows the magnitude,
    /// so a small part next to a large one is shown in the same unit and stays comparable.
    /// </summary>
    /// <remarks>
    /// A part below a billionth of the magnitude is rounding noise of the calculation,
    /// for example the imaginary part of a circuit exactly at resonance, and is shown as 0.
    /// </remarks>
    public static (string Value, string Unit) FormatComplex(Complex value, string baseUnit)
    {
        double magnitude = value.Magnitude;

        if (magnitude == 0)
        {
            return ("0", baseUnit);
        }

        if (!double.IsFinite(magnitude))
        {
            return ("∞", baseUnit);
        }

        double real = Math.Abs(value.Real) < magnitude * 1e-9 ? 0 : value.Real;
        double imaginary = Math.Abs(value.Imaginary) < magnitude * 1e-9 ? 0 : value.Imaginary;

        // A plain number without a unit gets no prefix, because "5 k" would be hard to read.
        (double factor, string prefix) = baseUnit.Length == 0 ? (1, "") : ChoosePrefix(RoundToSignificantDigits(magnitude));
        string realText = Format(real / factor, Scale.Linear);
        string imaginaryText = Format(Math.Abs(imaginary) / factor, Scale.Linear);
        string sign = imaginary < 0 ? "−" : "+";

        return ($"{realText} {sign} j{imaginaryText}", prefix + baseUnit);
    }

    /// <summary>
    /// Formats an angle in degrees with two decimal places, for example "−36.87".
    /// </summary>
    public static string FormatAngle(double angleDegree)
    {
        // Prevents "−0.00" for angles that are just below zero.
        if (Math.Abs(angleDegree) < 0.005)
        {
            angleDegree = 0;
        }

        return WithMinus(angleDegree.ToString("0.00", Invariant));
    }

    /// <summary>
    /// Formats a value in the style of an input field, for example a standard cross-section in a list of suggestions
    /// or a limit in a message. Four significant digits are enough by default.
    /// Values that are calculated further should use more digits, so rounding does not show up in the results.
    /// </summary>
    public static string FormatInput(double value, int significantDigits = 4)
    {
        return value.ToString("G" + significantDigits, Invariant);
    }
}

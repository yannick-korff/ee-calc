namespace EeCalc.Core;

public enum BandColor
{
    Black,
    Brown,
    Red,
    Orange,
    Yellow,
    Green,
    Blue,
    Violet,
    Grey,
    White,
    Gold,
    Silver,
}

/// <summary>
/// A resistor value in colours and back.
/// </summary>
/// <remarks>
/// The colour code of IEC 60062: 3 bands are two digits and the multiplier without a tolerance band. 4 bands add the
/// tolerance. 5 bands have three digits, and a 6th band gives the temperature coefficient. Black to white are the digits
/// 0 to 9 and the multipliers 10⁰ to 10⁹. Gold and silver are the multipliers 0.1 and 0.01. The tolerances and
/// temperature coefficients are the ones of IEC 60062:2016. Some older tables give grey as ±0.05 % instead of ±0.01 %.
/// </remarks>
public static class ResistorColorCode
{
    /// <summary>
    /// The tolerance of a resistor without a tolerance band.
    /// </summary>
    public const double NoBandTolerancePercent = 20;

    public static int? Digit(BandColor color) => color <= BandColor.White ? (int)color : null;

    public static int? MultiplierExponent(BandColor color) => color switch
    {
        BandColor.Gold => -1,
        BandColor.Silver => -2,
        _ => (int)color,
    };

    public static double? TolerancePercent(BandColor color) => color switch
    {
        BandColor.Brown => 1,
        BandColor.Red => 2,
        BandColor.Orange => 0.05,
        BandColor.Yellow => 0.02,
        BandColor.Green => 0.5,
        BandColor.Blue => 0.25,
        BandColor.Violet => 0.1,
        BandColor.Grey => 0.01,
        BandColor.Gold => 5,
        BandColor.Silver => 10,
        _ => null,
    };

    public static double? TemperatureCoefficientPpm(BandColor color) => color switch
    {
        BandColor.Black => 250,
        BandColor.Brown => 100,
        BandColor.Red => 50,
        BandColor.Orange => 15,
        BandColor.Yellow => 25,
        BandColor.Green => 20,
        BandColor.Blue => 10,
        BandColor.Violet => 5,
        BandColor.Grey => 1,
        _ => null,
    };

    /// <summary>
    /// The value of the digit bands and the multiplier band, for example brown, black, red = 10 · 10² = 1 kΩ.
    /// </summary>
    public static double Ohm(IReadOnlyList<BandColor> digits, BandColor multiplier)
    {
        int mantissa = 0;

        foreach (BandColor color in digits)
        {
            int digit = Digit(color) ?? throw new ArgumentException($"{color} is no digit; gold and silver only appear as multiplier or tolerance.");
            mantissa = 10 * mantissa + digit;
        }

        return Scale(mantissa, MultiplierExponent(multiplier)!.Value);
    }

    /// <summary>
    /// The digit bands and the multiplier band for a value, rounded to the given number of significant digits.
    /// Returns the value the bands really show, which differs from the given one if it had more digits.
    /// </summary>
    public static (BandColor[] Digits, BandColor Multiplier, double ShownOhm) Encode(double ohm, int significantDigits)
    {
        Guard.Positive(ohm);

        if (significantDigits is < 2 or > 3)
        {
            throw new ArgumentOutOfRangeException(nameof(significantDigits), significantDigits, "A resistor has two or three digit bands.");
        }

        int exponent = (int)Math.Floor(Math.Log10(ohm)) - (significantDigits - 1);
        // A half rounds up, as on paper. Math.Round alone would round 46.5 to the even 46.
        int mantissa = (int)Math.Round(ohm / Math.Pow(10, exponent), MidpointRounding.AwayFromZero);
        int limit = (int)Math.Pow(10, significantDigits);

        // Rounding up can give one digit too many, for example 9.96 Ω to 10.0 with two digits.
        if (mantissa >= limit)
        {
            mantissa /= 10;
            exponent++;
        }

        if (exponent < -2 || exponent > 9)
        {
            throw new ArgumentOutOfRangeException(nameof(ohm), ohm, "The value lies outside what the colour code can show.");
        }

        var digits = new BandColor[significantDigits];

        for (int index = significantDigits - 1, rest = mantissa; index >= 0; index--, rest /= 10)
        {
            digits[index] = (BandColor)(rest % 10);
        }

        BandColor multiplier = exponent switch
        {
            -1 => BandColor.Gold,
            -2 => BandColor.Silver,
            _ => (BandColor)exponent,
        };

        return (digits, multiplier, Scale(mantissa, exponent));
    }

    /// <summary>
    /// Mantissa times a power of ten, divided for a negative exponent, so 47 · 10⁻¹ is exactly 4.7 and not 4.7000000000000002.
    /// </summary>
    private static double Scale(int mantissa, int exponent)
    {
        return exponent >= 0 ? mantissa * Math.Pow(10, exponent) : mantissa / Math.Pow(10, -exponent);
    }
}

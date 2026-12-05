namespace EeCalc.Web.Inputs;

/// <summary>
/// Reads the number inputs of a card and gives a message if one is not valid, always in the same words:
/// "The frequency must be greater than zero." A hint for the user can follow, for example
/// "Use 0 if there is no cable.".
/// </summary>
/// <remarks>
/// The message is given back as an out parameter, so a card can pass its own field:
/// if (!InputReader.TryReadPositive(text, "distance", out double distance, out errorMessage)) { return; }
/// </remarks>
public static class InputReader
{
    public const string RangeMessage = "The inputs are outside the range that can be calculated.";

    /// <summary>
    /// The message for a text that is no number at all. It is kept apart from the range messages,
    /// so a typo is not reported as "must be greater than zero".
    /// </summary>
    public static string NotANumberMessage(string name) =>
        $"The {name} is not a number. Allowed are for example 4.7, 4,7, 1e-3, 10k and 4k7.";

    /// <summary>
    /// Any number, also zero or negative, for example a level in dB.
    /// </summary>
    public static bool TryReadNumber(string text, string name, out double value, out string? message, string? hint = null)
    {
        message = null;

        if (NumberFormatting.TryParse(text, out value))
        {
            return true;
        }

        message = WithHint(NotANumberMessage(name), hint);
        return false;
    }

    /// <summary>
    /// A number greater than zero, for example a distance in meters.
    /// </summary>
    public static bool TryReadPositive(string text, string name, out double value, out string? message, string? hint = null)
    {
        message = null;

        if (!NumberFormatting.TryParse(text, out value))
        {
            message = WithHint(NotANumberMessage(name), hint);
            return false;
        }

        if (value > 0)
        {
            return true;
        }

        message = WithHint($"The {name} must be greater than zero.", hint);
        return false;
    }

    /// <summary>
    /// A number greater than zero in the selected unit, converted into the SI unit, for example
    /// 100 MHz into 1e8 Hz. A value like 1e308 GHz becomes infinite in Hz and cannot be calculated,
    /// so it gives the range message instead.
    /// </summary>
    public static bool TryReadPositive(
        string text, string unitSymbol, UnitOption[] units, string name, out double siValue, out string? message, string? hint = null)
    {
        siValue = 0;

        if (!TryReadPositive(text, name, out double value, out message, hint))
        {
            return false;
        }

        siValue = UnitOption.ToSi(value, unitSymbol, units);

        if (!double.IsFinite(siValue) || siValue <= 0 || NumberFormatting.IsTiny(siValue))
        {
            message = RangeMessage;
            return false;
        }

        return true;
    }

    /// <summary>
    /// A number that may be zero but not negative, for example the resistance of a coil, which can be ideal.
    /// </summary>
    public static bool TryReadNotNegative(string text, string name, out double value, out string? message, string? hint = null)
    {
        message = null;

        if (!NumberFormatting.TryParse(text, out value))
        {
            message = WithHint(NotANumberMessage(name), hint);
            return false;
        }

        if (value >= 0)
        {
            return true;
        }

        message = WithHint($"The {name} must be zero or more.", hint);
        return false;
    }

    /// <summary>
    /// A number of zero or more in the selected unit, converted into the SI unit.
    /// </summary>
    public static bool TryReadNotNegative(
        string text, string unitSymbol, UnitOption[] units, string name, out double siValue, out string? message, string? hint = null)
    {
        siValue = 0;

        if (!TryReadNotNegative(text, name, out double value, out message, hint))
        {
            return false;
        }

        return TryConvert(value, unitSymbol, units, out siValue, out message);
    }

    /// <summary>
    /// Any number in the selected unit, for example a source voltage that can be negative.
    /// </summary>
    public static bool TryReadNumber(
        string text, string unitSymbol, UnitOption[] units, string name, out double siValue, out string? message, string? hint = null)
    {
        siValue = 0;

        if (!TryReadNumber(text, name, out double value, out message, hint))
        {
            return false;
        }

        return TryConvert(value, unitSymbol, units, out siValue, out message);
    }

    /// <summary>
    /// An optional input greater than zero. An empty field is valid and gives null,
    /// for example a load that is not connected.
    /// </summary>
    public static bool TryReadOptionalPositive(
        string text, string unitSymbol, UnitOption[] units, string name, out double? siValue, out string? message, string? hint = null)
    {
        siValue = null;
        message = null;

        if (string.IsNullOrWhiteSpace(text))
        {
            return true;
        }

        if (!TryReadPositive(text, unitSymbol, units, name, out double value, out message, hint))
        {
            return false;
        }

        siValue = value;
        return true;
    }

    /// <summary>
    /// An optional input greater than zero without a unit, for example a relative permeability.
    /// </summary>
    public static bool TryReadOptionalPositive(string text, string name, out double? value, out string? message, string? hint = null)
    {
        value = null;
        message = null;

        if (string.IsNullOrWhiteSpace(text))
        {
            return true;
        }

        if (!TryReadPositive(text, name, out double result, out message, hint))
        {
            return false;
        }

        value = result;
        return true;
    }

    /// <summary>
    /// A percentage between 0 and 100, both excluded, for example a duty cycle or a voltage drop limit.
    /// </summary>
    public static bool TryReadPercent(string text, string name, out double percent, out string? message)
    {
        message = null;

        if (!NumberFormatting.TryParse(WithoutPercentSign(text), out percent))
        {
            message = NotANumberMessage(name);
            return false;
        }

        if (percent > 0 && percent < 100)
        {
            return true;
        }

        message = $"The {name} must be greater than 0 % and less than 100 %.";
        return false;
    }

    /// <summary>
    /// The field label already says %, but many users type "5 %" anyway. The sign is dropped, so it gives no error.
    /// </summary>
    private static string WithoutPercentSign(string text) => text.Trim().TrimEnd('%');

    /// <summary>
    /// A percentage greater than 0 and at most 100, as a fraction from 0 to 1. Unlike <see cref="TryReadPercent"/>,
    /// 100 % is allowed: an ideal motor, a loss-free converter or the full capacity of a battery.
    /// </summary>
    public static bool TryReadFraction(string text, string name, out double fraction, out string? message)
    {
        message = null;
        fraction = 0;

        if (!NumberFormatting.TryParse(WithoutPercentSign(text), out double percent))
        {
            message = NotANumberMessage(name);
            return false;
        }

        if (percent > 0 && percent <= 100)
        {
            fraction = percent / 100;
            return true;
        }

        message = $"The {name} must be greater than 0 % and at most 100 %.";
        return false;
    }

    /// <summary>
    /// A power factor cos φ greater than 0 and at most 1.
    /// </summary>
    public static bool TryReadPowerFactor(string text, string name, out double powerFactor, out string? message)
    {
        message = null;

        if (!NumberFormatting.TryParse(text, out powerFactor))
        {
            message = NotANumberMessage(name);
            return false;
        }

        if (powerFactor > 0 && powerFactor <= 1)
        {
            return true;
        }

        message = $"The {name} must be greater than 0 and at most 1.";
        return false;
    }

    /// <summary>
    /// A whole number in a range, for example a number of turns.
    /// </summary>
    public static bool TryReadCount(string text, string name, int minimum, int maximum, out int count, out string? message)
    {
        message = null;

        if (!int.TryParse(text.Trim(), out count))
        {
            message = $"The {name} is not a whole number. Allowed are whole numbers from {minimum} to {maximum}.";
            return false;
        }

        if (count >= minimum && count <= maximum)
        {
            return true;
        }

        message = $"The {name} must be from {minimum} to {maximum}.";
        return false;
    }

    private static bool TryConvert(double value, string unitSymbol, UnitOption[] units, out double siValue, out string? message)
    {
        message = null;
        siValue = UnitOption.ToSi(value, unitSymbol, units);

        if (!double.IsFinite(siValue) || (value != 0 && siValue == 0) || NumberFormatting.IsTiny(siValue))
        {
            message = RangeMessage;
            return false;
        }

        return true;
    }

    private static string WithHint(string message, string? hint)
    {
        return hint is null ? message : $"{message} {hint}";
    }
}

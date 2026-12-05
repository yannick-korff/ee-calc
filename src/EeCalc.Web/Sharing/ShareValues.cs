namespace EeCalc.Web.Sharing;

/// <summary>
/// The inputs of a card in a shared link, each with a name, for example
/// "length=50&amp;lengthUnit=m". The link then looks like …/#voltage-drop?length=50&amp;lengthUnit=m.
/// </summary>
/// <remarks>
/// A link can be old or edited by hand. So every value is checked when it is read, and a missing or
/// invalid value keeps the default of the card. Because the values have names, an old link still works
/// when a card gets a new input later.
/// </remarks>
public sealed class ShareValues
{
    private readonly Dictionary<string, string> values = [];

    /// <summary>
    /// Sets a value. Together with the object initializer, a card can list its inputs like this:
    /// new ShareValues { ["length"] = lengthText, ["lengthUnit"] = lengthUnit }.
    /// </summary>
    public string this[string name]
    {
        get => values[name];
        set => values[name] = value;
    }

    // ---------- Text in the link ----------

    /// <summary>
    /// Writes all values into one text for the link. Special characters like µ, Ω or &amp; are escaped.
    /// </summary>
    public string ToText()
    {
        IEnumerable<string> pairs = values.Select(pair =>
            Uri.EscapeDataString(pair.Key) + "=" + Uri.EscapeDataString(pair.Value));

        return string.Join("&", pairs);
    }

    /// <summary>
    /// Reads the values from the text of a link. Parts without a "=" are skipped.
    /// </summary>
    public static ShareValues Parse(string text)
    {
        ShareValues result = new();

        foreach (string pair in text.Split('&', StringSplitOptions.RemoveEmptyEntries))
        {
            int separatorIndex = pair.IndexOf('=');

            if (separatorIndex <= 0)
            {
                continue;
            }

            string name = Uri.UnescapeDataString(pair[..separatorIndex]);
            string value = Uri.UnescapeDataString(pair[(separatorIndex + 1)..]);
            result.values[name] = value;
        }

        return result;
    }

    // ---------- Reading single values ----------

    /// <summary>
    /// Whether the link contains the value, for a card that saves either one input or another.
    /// </summary>
    public bool Has(string name)
    {
        return values.ContainsKey(name);
    }

    /// <summary>
    /// A text input. Any text is allowed, because the card shows an error message for invalid numbers anyway.
    /// </summary>
    public string Get(string name, string fallback)
    {
        return values.GetValueOrDefault(name, fallback);
    }

    /// <summary>
    /// A select box with fixed options, for example the conductor material.
    /// </summary>
    public string GetOneOf(string name, string fallback, IEnumerable<string> options)
    {
        return values.TryGetValue(name, out string? value) && options.Contains(value) ? value : fallback;
    }

    /// <summary>
    /// A unit from one of the lists in <see cref="UnitOption"/>, for example "MHz".
    /// </summary>
    public string GetUnit(string name, string fallback, UnitOption[] units)
    {
        return GetOneOf(name, fallback, units.Select(unit => unit.Symbol));
    }

    /// <summary>
    /// A select box for an enum, written with the name of the value, for example "ThreePhase".
    /// If the card offers only some of the values, they are given as options.
    /// </summary>
    public TEnum GetEnum<TEnum>(string name, TEnum fallback, IEnumerable<TEnum>? options = null)
        where TEnum : struct, Enum
    {
        // Only the exact name counts. Enum.TryParse alone would also take numbers like "2"
        // or lists like "LowPass,HighPass".
        if (!values.TryGetValue(name, out string? value) || !Enum.GetNames<TEnum>().Contains(value))
        {
            return fallback;
        }

        TEnum result = Enum.Parse<TEnum>(value);
        bool isOffered = options is null || options.Contains(result);

        return isOffered ? result : fallback;
    }

    /// <summary>
    /// A whole number in a range, for example the number of LEDs in a string.
    /// </summary>
    public int GetInt(string name, int fallback, int minimum, int maximum)
    {
        if (values.TryGetValue(name, out string? value)
            && int.TryParse(value, out int result)
            && result >= minimum && result <= maximum)
        {
            return result;
        }

        return fallback;
    }

    /// <summary>
    /// A checkbox, written as 1 or 0.
    /// </summary>
    public bool GetBool(string name, bool fallback)
    {
        return values.GetValueOrDefault(name) switch
        {
            "1" => true,
            "0" => false,
            _ => fallback,
        };
    }

    public static string FromBool(bool value) => value ? "1" : "0";
}

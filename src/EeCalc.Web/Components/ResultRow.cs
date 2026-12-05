namespace EeCalc.Web.Components;

/// <summary>
/// One line in a result table: an optional label, the formatted value and its unit.
/// </summary>
/// <remarks>
/// Rows are created with the factory methods, for example <see cref="Linear"/> or <see cref="WithPrefix"/>,
/// so every card formats its results in the same way.
/// </remarks>
public sealed class ResultRow
{
    private ResultRow(string value, string unit, string? label, RowMark mark)
    {
        Value = value;
        Unit = unit;
        Label = label;
        Mark = mark;
    }

    public string Value { get; }

    public string Unit { get; }

    /// <summary>
    /// A short description in front of the value, for example "U_out". Can be empty.
    /// </summary>
    public string? Label { get; }

    /// <summary>
    /// Whether the row is the answer of the card or repeats the entered value. Most rows are neither.
    /// </summary>
    public RowMark Mark { get; }

    /// <summary>
    /// A result that is not a number, or infinite by an overflow, would be shown as "NaN" or "∞". It throws instead,
    /// which the card turns into the range message (see CalculatorCard). Only a row that is infinite by its meaning,
    /// for example the Q of a lossless circuit, passes <paramref name="mayBeInfinite"/>.
    /// </summary>
    private static void GuardResult(double value, bool mayBeInfinite)
    {
        if (double.IsNaN(value) || (double.IsInfinity(value) && !mayBeInfinite))
        {
            throw new ArgumentOutOfRangeException(nameof(value), value, "A result is outside the range that can be calculated.");
        }
    }

    /// <summary>
    /// A linear value in a fixed unit, for example 223.607 mV.
    /// </summary>
    public static ResultRow Linear(double value, string unit, string? label = null, RowMark mark = RowMark.None, bool mayBeInfinite = false)
    {
        GuardResult(value, mayBeInfinite);
        return new ResultRow(NumberFormatting.Format(value, Scale.Linear), unit, label, mark);
    }

    /// <summary>
    /// A linear value with a metric prefix that fits its size, for example 0.1249 m as 124.9 mm.
    /// </summary>
    public static ResultRow WithPrefix(double value, string baseUnit, string? label = null, RowMark mark = RowMark.None, bool mayBeInfinite = false)
    {
        GuardResult(value, mayBeInfinite);
        (string formattedValue, string unit) = NumberFormatting.FormatWithPrefix(value, baseUnit);
        return new ResultRow(formattedValue, unit, label, mark);
    }

    /// <summary>
    /// A logarithmic value with two decimal places, for example −3.01 dB.
    /// </summary>
    public static ResultRow InDecibel(double value, string unit, string? label = null, RowMark mark = RowMark.None)
    {
        return new ResultRow(NumberFormatting.Format(value, Scale.Logarithmic), unit, label, mark);
    }

    /// <summary>
    /// An angle in degrees with two decimal places, for example −36.87°.
    /// </summary>
    public static ResultRow Angle(double angleDegree, string? label = null, RowMark mark = RowMark.None)
    {
        GuardResult(angleDegree, mayBeInfinite: false);
        return new ResultRow(NumberFormatting.FormatAngle(angleDegree), "°", label, mark);
    }

    /// <summary>
    /// A complex value in cartesian form, for example 3 + j4 Ω.
    /// </summary>
    public static ResultRow Complex(System.Numerics.Complex value, string baseUnit, string? label = null, RowMark mark = RowMark.None)
    {
        GuardResult(value.Magnitude, mayBeInfinite: true);
        (string formattedValue, string unit) = NumberFormatting.FormatComplex(value, baseUnit);
        return new ResultRow(formattedValue, unit, label, mark);
    }

    /// <summary>
    /// A complex value in both forms: cartesian in one row, then magnitude and angle in two rows,
    /// so each number can be copied on its own. The labels are "Z", "|Z|" and "φ_Z" for the name "Z".
    /// </summary>
    public static IEnumerable<ResultRow> ComplexBothForms(System.Numerics.Complex value, string baseUnit, string name, RowMark mark = RowMark.None)
    {
        yield return Complex(value, baseUnit, name, mark);
        yield return baseUnit.Length == 0
            ? Linear(value.Magnitude, "", $"|{name}|", mayBeInfinite: true)
            : WithPrefix(value.Magnitude, baseUnit, $"|{name}|", mayBeInfinite: true);

        // A zero has no angle, so the row is left out instead of showing a meaningless 0°.
        if (value.Magnitude > 0 && double.IsFinite(value.Magnitude))
        {
            yield return Angle(Phasor.AngleDegree(value), $"φ_{name}");
        }
    }

    /// <summary>
    /// A text instead of a number, for example the damping case "underdamped".
    /// </summary>
    public static ResultRow Text(string text, string? label = null, RowMark mark = RowMark.None)
    {
        return new ResultRow(text, "", label, mark);
    }
}

/// <summary>
/// The meaning of a marked result row. It is the same in all tools (see "Conventions" in the README).
/// </summary>
public enum RowMark
{
    None,

    /// <summary>
    /// The answer to the question of the card, for example the needed amplifier power.
    /// It is green and bold, and a "›" in front marks it without color.
    /// </summary>
    Result,

    /// <summary>
    /// The entered value, shown again among the converted values. It is muted and tagged "input",
    /// because the user knows it already. It is not green, so it does not compete with a result.
    /// </summary>
    Input,
}

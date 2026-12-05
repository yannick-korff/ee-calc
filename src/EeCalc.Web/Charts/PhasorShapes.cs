using System.Numerics;

namespace EeCalc.Web.Charts;

/// <summary>
/// An arrow in a phasor diagram. Most arrows start at the origin. In a power triangle or a chain
/// of voltages, an arrow starts at the tip of the one before.
/// </summary>
/// <param name="Group">Arrows of one group share a scale, for example "U" for all voltages.</param>
public sealed record PhasorArrow(Complex Start, Complex End, string Label, CurveStyle Style = CurveStyle.Main, string Group = "")
{
    public static PhasorArrow FromOrigin(Complex end, string label, CurveStyle style = CurveStyle.Main, string group = "")
    {
        return new PhasorArrow(Complex.Zero, end, label, style, group);
    }
}

/// <summary>
/// A curve in the complex plane, for example the locus of an impedance over the frequency.
/// </summary>
public sealed record PhasorCurve(IReadOnlyList<Complex> Points, CurveStyle Style = CurveStyle.Dotted, string Group = "");

/// <summary>
/// A dot in the complex plane, for example the shifted star point of an unbalanced load.
/// </summary>
public readonly record struct PhasorDot(Complex Value, string Group = "");

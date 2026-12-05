namespace EeCalc.Web.Charts;

/// <summary>
/// How a line is drawn. The main line is green and solid, and the others are gray and dashed or dotted.
/// So the result of the card stands out, and the rest stays readable in light and dark mode.
/// </summary>
public enum CurveStyle
{
    Main,
    Dashed,
    Dotted,
    MainDashed,
}

/// <summary>
/// A point of a line in the units of the chart, for example a frequency in Hz and a gain in dB.
/// </summary>
public readonly record struct ChartPoint(double X, double Y);

/// <summary>
/// A line in a chart with its name for the legend.
/// </summary>
public sealed record ChartCurve(string Label, IReadOnlyList<ChartPoint> Points, CurveStyle Style = CurveStyle.Main)
{
    public static string CssClass(CurveStyle style) => style switch
    {
        CurveStyle.Dashed => "dashed",
        CurveStyle.Dotted => "dotted",
        CurveStyle.MainDashed => "main dashed",
        _ => "main",
    };
}

/// <summary>
/// A horizontal line at a value, for example the final value of a charging curve.
/// </summary>
public readonly record struct ChartLevel(double Y, string Label);

/// <summary>
/// One bar of a spectrum: the order of the harmonic (0 for DC, 1 for the fundamental) and its height.
/// </summary>
public readonly record struct SpectrumBar(int Order, double Value);

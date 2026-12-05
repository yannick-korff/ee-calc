using System.Globalization;

namespace EeCalc.Web.Charts;

/// <summary>
/// A linear axis with round grid steps of 1, 2 or 5 times a power of ten, and one metric prefix for all labels.
/// For example 0 to 4.6 ms becomes 0, 1, 2, 3, 4, 5 with the unit "ms" at the end of the axis.
/// </summary>
public sealed class LinearAxis
{
    /// <summary>
    /// About this many grid steps fit on an axis of a card without crowding the labels.
    /// </summary>
    private const int TargetStepCount = 5;

    public LinearAxis(double lowest, double highest, string baseUnit, bool usesPrefix = true)
    {
        if (!double.IsFinite(lowest) || !double.IsFinite(highest))
        {
            throw new ArgumentOutOfRangeException(nameof(lowest), "The axis needs finite limits.");
        }

        // A flat line, for example a constant voltage, still gets an axis around its value.
        if (highest - lowest <= Math.Abs(highest) * 1e-9)
        {
            double halfSpan = highest == 0 ? 1 : Math.Abs(highest) * 0.5;
            lowest -= halfSpan;
            highest += halfSpan;
        }

        // Extreme inputs can give a span beyond the range of a double, which has no grid.
        if (!double.IsFinite(highest - lowest))
        {
            throw new ArgumentOutOfRangeException(nameof(highest), "The axis is too long to be drawn.");
        }

        Step = NiceStep((highest - lowest) / TargetStepCount);
        Lowest = Math.Floor(lowest / Step + 1e-9) * Step;
        Highest = Math.Ceiling(highest / Step - 1e-9) * Step;

        // Rounding out to whole steps can pass the largest double, for example 1.7e308 up to 2e308.
        // A span of a few steps is also lost below the precision of a double far from zero.
        if (!double.IsFinite(Lowest) || !double.IsFinite(Highest) || !(Step > 0) || (Highest - Lowest) / Step > 100)
        {
            throw new ArgumentOutOfRangeException(nameof(highest), "The axis is too long to be drawn.");
        }

        (Factor, string prefix) = usesPrefix
            ? NumberFormatting.ChoosePrefix(Math.Max(Math.Abs(Lowest), Math.Abs(Highest)))
            : (1, "");
        Unit = prefix + baseUnit;
    }

    public double Lowest { get; }

    public double Highest { get; }

    public double Step { get; }

    /// <summary>
    /// The factor of the prefix in the labels, for example 1e-3 for "ms".
    /// </summary>
    public double Factor { get; }

    /// <summary>
    /// The unit with its prefix, for example "ms".
    /// </summary>
    public string Unit { get; }

    /// <summary>
    /// The values of the grid lines with their labels in the unit with prefix.
    /// </summary>
    public IEnumerable<(double Value, string Label)> Ticks()
    {
        int count = (int)Math.Round((Highest - Lowest) / Step);

        for (int index = 0; index <= count; index++)
        {
            double value = Lowest + index * Step;
            double scaled = Math.Round(value / Factor, 9);

            // Prevents "−0".
            if (scaled == 0)
            {
                scaled = 0;
            }

            // The typographic minus, as in the results.
            yield return (value, scaled.ToString("G6", CultureInfo.InvariantCulture).Replace('-', '−'));
        }
    }

    private static double NiceStep(double roughStep)
    {
        double power = Math.Pow(10, Math.Floor(Math.Log10(roughStep)));
        double mantissa = roughStep / power;

        double niceMantissa = mantissa <= 1 ? 1 : mantissa <= 2 ? 2 : mantissa <= 5 ? 5 : 10;
        return niceMantissa * power;
    }
}

/// <summary>
/// The coordinate system of a chart with two linear axes, for example a voltage over the time.
/// It has the same size and margins as <see cref="FrequencyChartScale"/>, so all charts of the page look alike.
/// </summary>
public sealed class LinearChartScale
{
    public const double Width = FrequencyChartScale.Width;
    public const double Height = FrequencyChartScale.Height;
    public const double Left = FrequencyChartScale.Left;
    public const double Top = FrequencyChartScale.Top;
    public const double PlotWidth = FrequencyChartScale.PlotWidth;
    public const double PlotHeight = FrequencyChartScale.PlotHeight;

    public LinearChartScale(LinearAxis xAxis, LinearAxis yAxis)
    {
        XAxis = xAxis;
        YAxis = yAxis;
    }

    public LinearAxis XAxis { get; }

    public LinearAxis YAxis { get; }

    public double X(double value)
    {
        return Left + (value - XAxis.Lowest) / (XAxis.Highest - XAxis.Lowest) * PlotWidth;
    }

    public double Y(double value)
    {
        return Top + (YAxis.Highest - value) / (YAxis.Highest - YAxis.Lowest) * PlotHeight;
    }

    /// <summary>
    /// An axis around all points of the curves, so every curve fits. Extra values, for example a final value
    /// or zero, can be included, so the axis does not start just below the lowest point.
    /// </summary>
    public static LinearChartScale Around(
        IEnumerable<ChartCurve> curves, string xUnit, string yUnit, params double[] includedY)
    {
        List<ChartPoint> points = curves.SelectMany(curve => curve.Points)
            .Where(point => double.IsFinite(point.X) && double.IsFinite(point.Y))
            .ToList();

        if (points.Count == 0)
        {
            throw new ArgumentOutOfRangeException(nameof(curves), "A chart needs at least one finite point.");
        }

        IEnumerable<double> yValues = points.Select(point => point.Y).Concat(includedY);
        var xAxis = new LinearAxis(points.Min(point => point.X), points.Max(point => point.X), xUnit);
        var yAxis = new LinearAxis(yValues.Min(), yValues.Max(), yUnit);

        return new LinearChartScale(xAxis, yAxis);
    }
}

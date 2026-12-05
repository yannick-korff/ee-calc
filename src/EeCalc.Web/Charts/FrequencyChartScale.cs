using System.Globalization;

namespace EeCalc.Web.Charts;

/// <summary>
/// One grid line of a chart: its position in SVG units and its label, which can be empty.
/// A minor line is drawn lighter, for example at 2 and 5 within a decade.
/// </summary>
public readonly record struct ChartGridLine(double Position, string Label, bool IsMinor = false);

/// <summary>
/// A vertical dashed line at a position of the x axis, for example a corner frequency or a time constant.
/// </summary>
public readonly record struct ChartMarker(double X, string Label);

/// <summary>
/// The coordinate system of a chart with a logarithmic x axis, usually the frequency.
/// It is shared by the Bode plot, the resonance curve and the power matching chart, so they look and scale the same way.
/// </summary>
/// <remarks>
/// All positions are in SVG units. The SVG scales with the width of the card, so the numbers
/// only define the proportions. The x axis covers whole decades. The value axis is
/// linear in whatever the chart passes in, for example a gain in dB or the decade of an impedance.
/// </remarks>
public sealed class FrequencyChartScale
{
    public const double Width = 480;
    public const double Height = 230;
    public const double Left = 42;
    public const double Right = 26;
    public const double Top = 22;
    public const double Bottom = 22;
    public const double PlotWidth = Width - Left - Right;
    public const double PlotHeight = Height - Top - Bottom;

    public FrequencyChartScale(double lowestDecade, double highestDecade, double bottomValue, double topValue, string xUnit = "Hz")
    {
        LowestDecade = lowestDecade;
        HighestDecade = highestDecade;
        BottomValue = bottomValue;
        TopValue = topValue;
        XUnit = xUnit;
    }

    /// <summary>
    /// The decade at the left end of the axis, for example 3 for 1 kHz.
    /// </summary>
    public double LowestDecade { get; }

    public double HighestDecade { get; }

    public double BottomValue { get; }

    public double TopValue { get; }

    /// <summary>
    /// The base unit of the x axis, "Hz" for a frequency or "Ω" for a load resistance.
    /// </summary>
    public string XUnit { get; }

    public double LowestFrequencyHz => Math.Pow(10, LowestDecade);

    public double HighestFrequencyHz => Math.Pow(10, HighestDecade);

    public bool Contains(double frequencyHz)
    {
        return frequencyHz >= LowestFrequencyHz && frequencyHz <= HighestFrequencyHz;
    }

    public double X(double frequencyHz)
    {
        double decade = Math.Log10(frequencyHz);
        return Left + (decade - LowestDecade) / (HighestDecade - LowestDecade) * PlotWidth;
    }

    public double Y(double value)
    {
        return Top + (TopValue - value) / (TopValue - BottomValue) * PlotHeight;
    }

    /// <summary>
    /// Grid lines at 1, 2 and 5 of every decade, as on log paper. Wide axes only label the whole
    /// decades, and with many decades only every second one, so the labels do not overlap.
    /// Narrow axes, like a sharp resonance, get more lines (1, 1.5, 2, 3, 5, 7)
    /// and label every line, because otherwise there would be hardly any.
    /// </summary>
    public IReadOnlyList<ChartGridLine> FrequencyGridLines()
    {
        var lines = new List<ChartGridLine>();

        if (!CanBeDivided(LowestDecade, HighestDecade, 1))
        {
            return lines;
        }

        double span = HighestDecade - LowestDecade;
        bool labelsEveryLine = span < 1.5;
        int decadeLabelStep = span > 7 ? 2 : 1;

        for (int decade = (int)Math.Floor(LowestDecade); decade <= (int)Math.Ceiling(HighestDecade); decade++)
        {
            double[] mantissas = labelsEveryLine ? [1, 1.5, 2, 3, 5, 7] : [1, 2, 5];

            foreach (double mantissa in mantissas)
            {
                double frequencyHz = mantissa * Math.Pow(10, decade);

                if (!Contains(frequencyHz))
                {
                    continue;
                }

                bool isDecade = mantissa == 1;
                bool hasLabel = labelsEveryLine || (isDecade && (decade - (int)Math.Ceiling(LowestDecade)) % decadeLabelStep == 0);
                lines.Add(new ChartGridLine(X(frequencyHz), hasLabel ? FormatAxisValue(frequencyHz) : "", IsMinor: !isDecade));
            }
        }

        return lines;
    }

    /// <summary>
    /// Grid lines for a linear value axis, for example a gain in dB or a phase in degrees,
    /// one every <paramref name="step"/>, labeled with the plain number.
    /// </summary>
    public IReadOnlyList<ChartGridLine> LinearGridLines(double step)
    {
        var lines = new List<ChartGridLine>();

        if (!CanBeDivided(BottomValue, TopValue, step))
        {
            return lines;
        }

        for (double value = BottomValue; value <= TopValue + step * 1e-9; value += step)
        {
            lines.Add(new ChartGridLine(Y(value), Math.Round(value, 6).ToString(CultureInfo.InvariantCulture)));
        }

        return lines;
    }

    /// <summary>
    /// Grid lines for a logarithmic value axis, where the value is the decade of a quantity,
    /// for example 3 for 1 kΩ. The labels get a metric prefix, like "1 mΩ" or "10 kΩ".
    /// With many decades, every second label is left out.
    /// </summary>
    public IReadOnlyList<ChartGridLine> DecadeGridLines(string baseUnit)
    {
        var lines = new List<ChartGridLine>();

        if (!CanBeDivided(BottomValue, TopValue, 1))
        {
            return lines;
        }

        int labelStep = TopValue - BottomValue > 8 ? 2 : 1;

        for (double decade = BottomValue; decade <= TopValue; decade++)
        {
            bool hasLabel = (TopValue - decade) % labelStep == 0;
            (string value, string unit) = NumberFormatting.FormatWithPrefix(Math.Pow(10, decade), baseUnit);
            lines.Add(new ChartGridLine(Y(decade), hasLabel ? $"{value} {unit}" : ""));
        }

        return lines;
    }

    /// <summary>
    /// SVG needs a decimal point, independent of the language of the browser.
    /// </summary>
    public static string Px(double value)
    {
        return value.ToString("0.#", CultureInfo.InvariantCulture);
    }

    public static string FormatFrequency(double frequencyHz)
    {
        (string value, string unit) = NumberFormatting.FormatWithPrefix(frequencyHz, "Hz");
        return $"{value} {unit}";
    }

    private string FormatAxisValue(double value)
    {
        (string text, string unit) = NumberFormatting.FormatWithPrefix(value, XUnit);
        return $"{text} {unit}";
    }

    /// <summary>
    /// The most grid lines on one axis. A chart needs far fewer.
    /// </summary>
    private const int MaximumLineCount = 1000;

    /// <summary>
    /// Whether an axis can be divided into grid lines with this step. Extreme inputs like 1e308 can give
    /// an infinite axis, or one so long that adding the step no longer changes the number.
    /// A loop over such an axis would never end and freeze the page.
    /// </summary>
    internal static bool CanBeDivided(double from, double to, double step)
    {
        return double.IsFinite(from) && double.IsFinite(to) && step > 0
            && (to - from) / step <= MaximumLineCount;
    }
}

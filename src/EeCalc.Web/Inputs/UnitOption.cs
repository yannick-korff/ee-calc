namespace EeCalc.Web.Inputs;

/// <summary>
/// A unit in a select box together with its factor to the SI unit, for example "kHz" with 1e3.
/// </summary>
/// <remarks>
/// The lists are collected here, so every card offers the same units for the same quantity.
/// A value is converted into the SI unit with <see cref="ToSi"/>, for example 100 kHz into 1e5 Hz.
/// Lengths for wires and gaps are given in mm and areas of cables in mm², because data sheets give them that way.
/// </remarks>
public sealed class UnitOption
{
    private UnitOption(string symbol, double factor)
    {
        Symbol = symbol;
        Factor = factor;
    }

    public string Symbol { get; }

    public double Factor { get; }

    public static readonly UnitOption[] Voltage =
    [
        new("µV", 1e-6), new("mV", 1e-3), new("V", 1), new("kV", 1e3),
    ];

    /// <summary>
    /// Voltages of mains, motors and transformers. Nobody types a transformer voltage in µV.
    /// </summary>
    public static readonly UnitOption[] MainsVoltage =
    [
        new("V", 1), new("kV", 1e3),
    ];

    public static readonly UnitOption[] Current =
    [
        new("µA", 1e-6), new("mA", 1e-3), new("A", 1), new("kA", 1e3),
    ];

    /// <summary>
    /// Currents of small parts like LEDs and sensors.
    /// </summary>
    public static readonly UnitOption[] SmallCurrent =
    [
        new("µA", 1e-6), new("mA", 1e-3), new("A", 1),
    ];

    public static readonly UnitOption[] Power =
    [
        new("mW", 1e-3), new("W", 1), new("kW", 1e3), new("MW", 1e6),
    ];

    /// <summary>
    /// Rated powers of motors and other machines, as on a nameplate.
    /// </summary>
    public static readonly UnitOption[] MachinePower =
    [
        new("W", 1), new("kW", 1e3), new("MW", 1e6),
    ];

    public static readonly UnitOption[] ApparentPower =
    [
        new("VA", 1), new("kVA", 1e3), new("MVA", 1e6),
    ];

    public static readonly UnitOption[] ReactivePower =
    [
        new("var", 1), new("kvar", 1e3), new("Mvar", 1e6),
    ];

    public static readonly UnitOption[] Frequency =
    [
        new("Hz", 1), new("kHz", 1e3), new("MHz", 1e6),
    ];

    public static readonly UnitOption[] Length =
    [
        new("µm", 1e-6), new("mm", 1e-3), new("cm", 1e-2), new("m", 1), new("km", 1e3),
    ];

    /// <summary>
    /// Lengths of cables and lines. A cable of some µm does not exist, so the list starts at cm.
    /// </summary>
    public static readonly UnitOption[] CableLength =
    [
        new("cm", 1e-2), new("m", 1), new("km", 1e3),
    ];

    public static readonly UnitOption[] Area =
    [
        new("mm²", 1e-6), new("cm²", 1e-4), new("m²", 1),
    ];

    public static readonly UnitOption[] Time =
    [
        new("ns", 1e-9), new("µs", 1e-6), new("ms", 1e-3), new("s", 1),
    ];

    public static readonly UnitOption[] Resistance =
    [
        new("mΩ", 1e-3), new("Ω", 1), new("kΩ", 1e3), new("MΩ", 1e6),
    ];

    public static readonly UnitOption[] Inductance =
    [
        new("nH", 1e-9), new("µH", 1e-6), new("mH", 1e-3), new("H", 1),
    ];

    /// <summary>
    /// Capacitors are labelled in pF, nF and µF, also large ones like 4700 µF. The mF is left out, as in the results
    /// (see <see cref="NumberFormatting.ChoosePrefix"/>). F stays for supercapacitors.
    /// </summary>
    public static readonly UnitOption[] Capacitance =
    [
        new("pF", 1e-12), new("nF", 1e-9), new("µF", 1e-6), new("F", 1),
    ];

    public static readonly UnitOption[] FluxDensity =
    [
        new("µT", 1e-6), new("mT", 1e-3), new("T", 1),
    ];

    public static double ToSi(double value, string symbol, UnitOption[] units)
    {
        foreach (UnitOption unit in units)
        {
            if (unit.Symbol == symbol)
            {
                return value * unit.Factor;
            }
        }

        throw new ArgumentException($"Unknown unit \"{symbol}\".", nameof(symbol));
    }
}

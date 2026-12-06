namespace EeCalc.Web.Inputs;

/// <summary>
/// The unit lists of this calculator, so every card offers the same units for the same quantity.
/// </summary>
/// <remarks>
/// The symbols are part of shared links (…&amp;frequencyUnit=kHz), so a symbol must not be removed from a list.
/// Lengths for wires and gaps are given in mm and areas of cables in mm², because data sheets give them that way.
/// </remarks>
public static class EeUnits
{
    public static readonly UnitOption[] Voltage =
    [
        new UnitOption("µV", 1e-6), new UnitOption("mV", 1e-3), new UnitOption("V", 1), new UnitOption("kV", 1e3),
    ];

    /// <summary>
    /// Voltages of mains, motors and transformers. Nobody types a transformer voltage in µV.
    /// </summary>
    public static readonly UnitOption[] MainsVoltage =
    [
        new UnitOption("V", 1), new UnitOption("kV", 1e3),
    ];

    public static readonly UnitOption[] Current =
    [
        new UnitOption("µA", 1e-6), new UnitOption("mA", 1e-3), new UnitOption("A", 1), new UnitOption("kA", 1e3),
    ];

    /// <summary>
    /// Currents of small parts like LEDs and sensors.
    /// </summary>
    public static readonly UnitOption[] SmallCurrent =
    [
        new UnitOption("µA", 1e-6), new UnitOption("mA", 1e-3), new UnitOption("A", 1),
    ];

    public static readonly UnitOption[] Power =
    [
        new UnitOption("mW", 1e-3), new UnitOption("W", 1), new UnitOption("kW", 1e3), new UnitOption("MW", 1e6),
    ];

    /// <summary>
    /// Rated powers of motors and other machines, as on a nameplate.
    /// </summary>
    public static readonly UnitOption[] MachinePower =
    [
        new UnitOption("W", 1), new UnitOption("kW", 1e3), new UnitOption("MW", 1e6),
    ];

    public static readonly UnitOption[] ApparentPower =
    [
        new UnitOption("VA", 1), new UnitOption("kVA", 1e3), new UnitOption("MVA", 1e6),
    ];

    public static readonly UnitOption[] ReactivePower =
    [
        new UnitOption("var", 1), new UnitOption("kvar", 1e3), new UnitOption("Mvar", 1e6),
    ];

    public static readonly UnitOption[] Frequency =
    [
        new UnitOption("Hz", 1), new UnitOption("kHz", 1e3), new UnitOption("MHz", 1e6),
    ];

    public static readonly UnitOption[] Length =
    [
        new UnitOption("µm", 1e-6), new UnitOption("mm", 1e-3), new UnitOption("cm", 1e-2), new UnitOption("m", 1), new UnitOption("km", 1e3),
    ];

    /// <summary>
    /// Lengths of cables and lines. A cable of some µm does not exist, so the list starts at cm.
    /// </summary>
    public static readonly UnitOption[] CableLength =
    [
        new UnitOption("cm", 1e-2), new UnitOption("m", 1), new UnitOption("km", 1e3),
    ];

    public static readonly UnitOption[] Area =
    [
        new UnitOption("mm²", 1e-6), new UnitOption("cm²", 1e-4), new UnitOption("m²", 1),
    ];

    public static readonly UnitOption[] Time =
    [
        new UnitOption("ns", 1e-9), new UnitOption("µs", 1e-6), new UnitOption("ms", 1e-3), new UnitOption("s", 1),
    ];

    public static readonly UnitOption[] Resistance =
    [
        new UnitOption("mΩ", 1e-3), new UnitOption("Ω", 1), new UnitOption("kΩ", 1e3), new UnitOption("MΩ", 1e6),
    ];

    public static readonly UnitOption[] Inductance =
    [
        new UnitOption("nH", 1e-9), new UnitOption("µH", 1e-6), new UnitOption("mH", 1e-3), new UnitOption("H", 1),
    ];

    /// <summary>
    /// Capacitors are labelled in pF, nF and µF, also large ones like 4700 µF. The mF is left out, as in the results
    /// (see <see cref="NumberFormatting.ChoosePrefix"/>). F stays for supercapacitors.
    /// </summary>
    public static readonly UnitOption[] Capacitance =
    [
        new UnitOption("pF", 1e-12), new UnitOption("nF", 1e-9), new UnitOption("µF", 1e-6), new UnitOption("F", 1),
    ];

    public static readonly UnitOption[] FluxDensity =
    [
        new UnitOption("µT", 1e-6), new UnitOption("mT", 1e-3), new UnitOption("T", 1),
    ];
}

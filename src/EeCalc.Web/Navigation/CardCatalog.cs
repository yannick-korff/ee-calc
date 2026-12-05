using EeCalc.Web.Cards;

namespace EeCalc.Web.Navigation;

/// <summary>
/// One calculator card: its address on the page, its title, its group and its component.
/// </summary>
/// <remarks>
/// The ID is the anchor in the URL, for example "voltage-drop" in …/ee-calc/#voltage-drop,
/// so it should not change once the page is online, or saved links would break.
/// The title is the heading of the card on the page, and the search finds cards by it.
/// </remarks>
public sealed class CardEntry
{
    public CardEntry(string id, string title, string group, Type componentType, bool isWide = false)
    {
        Id = id;
        Title = title;
        Group = group;
        ComponentType = componentType;
        IsWide = isWide;
    }

    public string Id { get; }

    public string Title { get; }

    public string Group { get; }

    public Type ComponentType { get; }

    /// <summary>
    /// A tall card takes two columns of the page, and its content flows in two columns inside,
    /// so it gets about half as high. This applies only with at least two columns. On a phone the card has the full width anyway.
    /// A card counts as tall if it has a chart or is at least 900 px high in one column of a 1920 px wide window.
    /// </summary>
    public bool IsWide { get; }
}

/// <summary>
/// All cards in the order of the page, grouped by topic. The page, the search, the path in the
/// header, the keyboard shortcuts and the phone menu all use this list, so a new card is only
/// added here.
/// </summary>
public static class CardCatalog
{
    /// <summary>
    /// The groups in the order of the page. The keys 1 to 7 jump to them.
    /// </summary>
    public static IReadOnlyList<string> Groups { get; } =
    [
        "dc", "practice", "fields", "ac", "transients", "three-phase", "signals",
    ];

    public static IReadOnlyList<CardEntry> All { get; } =
    [
        new("ohms-law", "Ohm's law and power", "dc", typeof(OhmsLawCard)),
        new("series-parallel", "Series and parallel", "dc", typeof(SeriesParallelCard)),
        new("voltage-divider", "Voltage divider", "dc", typeof(VoltageDividerCard), isWide: true),
        new("thevenin", "Thévenin and Norton source", "dc", typeof(TheveninCard)),

        new("conductor-resistance", "Conductor resistance and temperature", "practice", typeof(ConductorResistanceCard), isWide: true),
        new("wire-gauge", "AWG and mm²", "practice", typeof(WireGaugeCard)),
        new("voltage-drop", "Voltage drop and cross-section", "practice", typeof(VoltageDropCard), isWide: true),
        new("fault-loop", "Disconnection and fault loop", "practice", typeof(FaultLoopCard), isWide: true),
        new("motor", "Motor current from the nameplate", "practice", typeof(MotorCard)),
        new("rectifier", "Rectifier and smoothing capacitor", "practice", typeof(RectifierCard), isWide: true),
        new("battery", "Battery runtime", "practice", typeof(BatteryCard)),
        new("led-resistor", "LED series resistor", "practice", typeof(LedResistorCard)),
        new("color-code", "Resistor colour code", "practice", typeof(ResistorColorCodeCard)),
        new("thermal", "Heat sink and junction temperature", "practice", typeof(ThermalCard)),

        new("capacitor", "Capacitor geometry", "fields", typeof(CapacitorCard)),
        new("magnetic-field", "Magnetic field of conductors and coils", "fields", typeof(MagneticFieldCard)),
        new("inductor", "Inductor geometry", "fields", typeof(InductorCard)),
        new("magnetic-circuit", "Magnetic circuit with air gap", "fields", typeof(MagneticCircuitCard), isWide: true),
        new("induction", "Induced voltage and force", "fields", typeof(InductionCard)),

        new("phasor", "Complex calculator", "ac", typeof(PhasorCard), isWide: true),
        new("impedance", "Impedance of R, L and C", "ac", typeof(ImpedanceCard), isWide: true),
        new("power", "AC power and compensation", "ac", typeof(PowerCard), isWide: true),
        new("resonance", "Resonant circuit", "ac", typeof(ResonanceCard), isWide: true),
        new("filter-bode", "RC and RL filter", "ac", typeof(FilterCard), isWide: true),

        new("rc-rl", "RC and RL switching", "transients", typeof(SwitchingCard), isWide: true),
        new("rlc-step", "RLC step response", "transients", typeof(RlcStepCard), isWide: true),

        new("three-phase", "Balanced three-phase load", "three-phase", typeof(ThreePhaseCard), isWide: true),
        new("unbalanced", "Unbalanced three-phase load", "three-phase", typeof(UnbalancedCard), isWide: true),
        new("transformer", "Power transformer", "three-phase", typeof(TransformerCard), isWide: true),

        new("fourier", "Fourier series", "signals", typeof(FourierCard), isWide: true),
        new("rms", "Waveform RMS and form factor", "signals", typeof(WaveformCard), isWide: true),
        new("harmonics", "Harmonics and THD", "signals", typeof(HarmonicsCard), isWide: true),
    ];

    /// <summary>
    /// The cards whose title, ID or group contain every word of the query, ignoring case.
    /// "volt dr" finds "Voltage drop and cross-section", "three" finds all cards of the three-phase group.
    /// </summary>
    public static IReadOnlyList<CardEntry> Search(string query)
    {
        string[] words = query.Split(' ', StringSplitOptions.RemoveEmptyEntries);

        return All
            .Where(entry => words.All(word =>
                $"{entry.Title} {entry.Id} {entry.Group}".Contains(word, StringComparison.OrdinalIgnoreCase)))
            .ToList();
    }
}

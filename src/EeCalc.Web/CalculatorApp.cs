using EeCalc.Web.Cards;
using EeCalc.Web.Layout;

namespace EeCalc.Web;

/// <summary>
/// What makes this calculator EE Calc: its names and texts for the shared layout and navigation,
/// and all its cards in the order of the page, grouped by topic.
/// </summary>
/// <remarks>
/// A new card is only added to <see cref="Catalog"/>. The page, the search, the path in the header,
/// the keyboard shortcuts and the phone menu all take it from there.
/// </remarks>
public static class CalculatorApp
{
    public static CardCatalog Catalog { get; } = new(
        groups:
        [
            "dc", "practice", "fields", "ac", "transients", "three-phase", "signals",
        ],
        cards:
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
        ]);

    public static CalcKitOptions Options { get; } = new()
    {
        Name = "EE Calc",
        Id = "ee-calc",
        HomeTitle = "EE Calc – Electrical engineering calculators in the browser",
        Subtitle = "Electrical engineering calculator for DC, AC, fields and three-phase.",
        SourceUrl = "https://github.com/yannick-korff/ee-calc",
        SearchExample = "drop or filter",
        Catalog = Catalog,
        PageExtras = typeof(PageDatalists),
    };
}

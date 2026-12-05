using System.Globalization;
using Bunit;
using EeCalc.Web.Components;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;

namespace EeCalc.Web.Tests;

/// <summary>
/// One worked example per card, rendered as in the app. The inputs come from a link and the value is read from the
/// result table. The expected values are worked by hand from the textbook formula named in each comment, not taken
/// from the code. So a wrong wiring between the inputs, the core and the table shows up.
/// </summary>
public class CardValueTests : BunitContext
{
    /// <summary>
    /// The table shows six significant digits. So a relative tolerance of 5e-4 still finds every real error.
    /// </summary>
    private const double Tolerance = 5e-4;

    public CardValueTests()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
        Services.AddSingleton<CardNavigator>();
    }

    [Theory]
    // R = U/I = 12 V / 0.5 A, P = U·I.
    [InlineData("ohms-law", "", "R", 24, "Ω")]
    [InlineData("ohms-law", "", "P", 6, "W")]
    // 1/R = 1/100 + 1/220 + 1/470 = 0.0166731 S.
    [InlineData("series-parallel", "parallel=1", "R", 59.9768, "Ω")]
    // Loaded divider: R2 ∥ R_L = 2.35 kΩ, U = 12 V · 2.35 / 12.35.
    [InlineData("voltage-divider", "loadResistance=4.7", "U_out", 2.28340, "V")]
    // I = U₀ / (R_i + R_L) = 12 V / 6 Ω, P = I²·R_L.
    [InlineData("thevenin", "", "I", 2, "A")]
    [InlineData("thevenin", "", "P", 16, "W")]
    // R = l / (κ·A) · (1 + α₂₀·Δθ) = 100 m / (58 S·m/mm² · 2.5 mm²) · (1 + 0.00393 · 50).
    [InlineData("conductor-resistance", "conductorTemperature=70", "R at θ", 825.17, "mΩ")]
    // ΔU = √3·I·l·(R'·cos φ + X'·sin φ) with R' at 70 °C gives 8.6721 V of 400 V.
    [InlineData("voltage-drop", "", "Δu", 2.16802, "%")]
    // R = (U_s − n·U_F) / I_F = (12 − 3·3.2) V / 20 mA.
    [InlineData("led-resistor", "", "R exact", 120, "Ω")]
    // T_j = T_a + P·ΣR_th = 40 °C + 15 W · 6 K/W.
    [InlineData("thermal", "", "T_j", 130, "°C")]
    // C = ε₀·A/d = 8.8542 pF/m · 100 cm² / 1 mm.
    [InlineData("capacitor", "", "C", 88.5419, "pF")]
    // H = I / (2π·r) = 100 A / (2π · 50 mm), B = µ₀·H.
    [InlineData("magnetic-field", "", "H", 318.310, "A/m")]
    [InlineData("magnetic-field", "", "B", 400, "µT")]
    // Wheeler's single-layer coil in SI form: L = µ₀·N²·A / (l + 0.45·D) with D = 20 mm, l = 40 mm, N = 50.
    [InlineData("inductor", "", "L", 20.1421, "µH")]
    // L = N² / (R_m,core + R_m,gap), R_m = l / (µ₀·µr·A): 40000 / (0.397887 + 3.97887) MA/Wb.
    [InlineData("magnetic-circuit", "", "L", 9.13918, "mH")]
    // Transformer equation U = 4.44·f·N·B̂·A = 4.443 · 50 Hz · 500 · 1.2 T · 10 cm².
    [InlineData("induction", "", "U (RMS)", 133.286, "V")]
    // |3 + j4 + 10∠−30°| = |11.6603 − j1|.
    [InlineData("phasor", "", "|z|", 11.7031, "")]
    // X = ωL − 1/(ωC) = 31.4159 − 14.4686 Ω, I = U / |Z|.
    [InlineData("impedance", "", "|Z|", 19.6777, "Ω")]
    [InlineData("impedance", "", "I", 11.6884, "A")]
    // Q_C = P·(tan φ₁ − tan φ₂) = 100 kW · (1.02020 − 0.328684). C = Q_C / (3·ω·U²) per capacitor in delta.
    [InlineData("power", "", "Q_C", 69.152, "kvar")]
    [InlineData("power", "", "C each (delta)", 458.578, "µF")]
    // f₀ = 1 / (2π·√(L·C)), Q = √(L/C) / R = 100 Ω / 10 Ω.
    [InlineData("resonance", "", "f₀", 15.9155, "kHz")]
    [InlineData("resonance", "", "Q", 10, "")]
    // C = 1/(ω₀²·L) = 1/((2π·10 kHz)² · 1 mH) = 1/(3.94784·10⁹ · 10⁻³) = 253.303 nF, and L = 1/(ω₀²·C) with 100 nF = 2.53303 mH.
    [InlineData("resonance", "find=Capacitance&resonanceFrequency=10", "C", 253.303, "nF")]
    [InlineData("resonance", "find=Inductance&resonanceFrequency=10", "L", 2.53303, "mH")]
    // Coil with ω₀ = 10⁵ 1/s, L = 1 mH and R = 50 Ω: C = L/((ω₀·L)² + R²) = 10⁻³/(100² + 50²) = 80 nF.
    [InlineData("resonance", "circuit=CoilParallelCapacitor&find=Capacitance&resonanceFrequency=15915.494309189535&resonanceFrequencyUnit=Hz&resistance=50", "C", 80, "nF")]
    // The same coil from C = 80 nF: X_C = 125 Ω, so ω₀·L = 62.5 Ω + √(62.5² − 50²) Ω = 100 Ω and L = 1 mH.
    [InlineData("resonance", "circuit=CoilParallelCapacitor&find=Inductance&resonanceFrequency=15915.494309189535&resonanceFrequencyUnit=Hz&resistance=50&capacitance=80", "L", 1, "mH")]
    // |H| = 1 / √(1 + (f/f_c)²) with f_c = 1/(2π·R·C) = 1.59155 kHz, at 10 kHz.
    [InlineData("filter-bode", "", "|H|", 0.157177, "")]
    // τ = R·C = 10 kΩ · 100 µF, i(0⁺) = U/R.
    [InlineData("rc-rl", "", "τ", 1, "s")]
    [InlineData("rc-rl", "", "i(0⁺)", 1.2, "mA")]
    // τ = L/R = 100 mH / 10 kΩ, i_L(∞) = U/R = 12 V / 10 kΩ, u_L(0⁺) = U − R·i_L(0) = 12 V.
    [InlineData("rc-rl", "circuit=Rl", "τ", 10, "µs")]
    [InlineData("rc-rl", "circuit=Rl", "i_L(∞)", 1.2, "mA")]
    [InlineData("rc-rl", "circuit=Rl", "u_L(0⁺)", 12, "V")]
    // ζ = (R/2)·√(C/L) = 0.1, overshoot = e^(−πζ/√(1 − ζ²)).
    [InlineData("rlc-step", "", "ζ", 0.1, "")]
    [InlineData("rlc-step", "", "Overshoot", 72.9248, "%")]
    // ω₀ = 1/√(10 mH · 1 µF) = 10⁴ rad/s. Nise, Control Systems Engineering: ω₀·t_r = 1.104 for ζ = 0.1, so
    // t_r = 110.4 µs. The exact bisection gives 1.10420/ω₀ = 110.420 µs.
    [InlineData("rlc-step", "", "Rise time 10–90 %", 110.420, "µs")]
    // Star: I = (400 V/√3) / 10 Ω, P = 3·I²·R.
    [InlineData("three-phase", "", "I line", 23.0940, "A")]
    [InlineData("three-phase", "", "P", 12.8, "kW")]
    // Delta: each Z sees 400 V, the power triples.
    [InlineData("three-phase", "connection=Delta", "P", 38.4, "kW")]
    // L3 open, no neutral: Z1 and Z2 in series across U12, I = 400 V / 30 Ω.
    [InlineData("unbalanced", "", "I_1", 13.3333, "A")]
    [InlineData("unbalanced", "", "Z₂", 266.667, "V")]
    // With neutral: each Z sees 230.94 V, I1 = 230.94 V / 10 Ω.
    [InlineData("unbalanced", "connection=StarWithNeutral", "I_1", 23.0940, "A")]
    // With an ideal neutral each load sees its rated U/√3, so it takes its rated power: 2 kW and 1 kW.
    // In delta each load sees its rated U = 400 V. I₁ = 2 kW / 230.940 V = 8.66025 A.
    [InlineData("unbalanced", "connection=StarWithNeutral&loadGivenAs=Power", "P_1", 2, "kW")]
    [InlineData("unbalanced", "connection=StarWithNeutral&loadGivenAs=Power", "P_2", 1, "kW")]
    [InlineData("unbalanced", "connection=StarWithNeutral&loadGivenAs=Power", "I_1", 8.66025, "A")]
    [InlineData("unbalanced", "connection=Delta&loadGivenAs=Power", "P_12", 2, "kW")]
    // I₂r = S_r / (√3·U₂r), I_k = I_r / u_k, η = P₂ / (P₂ + P₀ + β²·P_k) = 425.25 / 429.846.
    [InlineData("transformer", "", "I_2r", 909.327, "A")]
    [InlineData("transformer", "", "I_k secondary", 15.1554, "kA")]
    [InlineData("transformer", "", "η", 98.9307, "%")]
    // ü = 20 kV / 400 V = 50, so 0.1 Ω on the secondary side appears as 2500 · 0.1 Ω = 250 Ω.
    [InlineData("transformer", "loadImpedance=0.1", "Load |Z| seen from primary", 250, "Ω")]
    // Square wave: Û₁ = 4/π·Û, THD = √(π²/8 − 1).
    [InlineData("fourier", "", "Û₁", 12.7324, "V")]
    [InlineData("fourier", "", "THD", 48.3426, "%")]
    // Triangle: Û₁ = 8/π²·Û.
    [InlineData("fourier", "shape=Triangle", "Û₁", 8.10569, "V")]
    // Half-wave rectified: U = Û/2, F = π/2.
    [InlineData("rms", "", "U (RMS)", 162.5, "V")]
    [InlineData("rms", "", "Form factor F", 1.57080, "")]
    // Sine: U = Û/√2. The average-responding meter is calibrated for a sine. So it reads U and its error is 0.
    [InlineData("rms", "shape=Sine", "Average-responding, DC coupled", 229.810, "V")]
    [InlineData("rms", "shape=Sine", "Average-responding error", 0, "%")]
    // I_h = √(3² + 1.5² + 0.8² + 0.4²) A = 3.47131 A, λ = I₁/I · cos φ₁ = 10 / 10.5854 · 0.98.
    [InlineData("harmonics", "", "THD_F", 34.7131, "%")]
    [InlineData("harmonics", "", "λ = P/S", 0.925806, "")]
    // 10 AWG after ASTM B258: d = 0.127 mm · 92^(26/39) = 2.58819 mm, A = π·d²/4 (table value 5.261 mm²).
    [InlineData("wire-gauge", "", "A", 5.26114, "mm²")]
    // d = 0.127 mm · 92^(26/39) = 2.58819 mm = 101.897 mil, which ASTM B258 rounds to 101.9 mil.
    [InlineData("wire-gauge", "", "d in mil", 101.897, "mil")]
    // A solid wire of 2.5 mm² has d = 2·√(2.5 mm²/π) = 1.78412 mm = 70.2411 mil.
    [InlineData("wire-gauge", "fromAwg=0&crossSection=2.5", "d solid in mil", 70.2411, "mil")]
    // ρ₈₀ = (1/58)·(1 + 0.00393·60) = 0.0213069 Ω·mm²/m, R_L = R_PE = ρ₈₀·30 m / 1.5 mm² = 0.426138 Ω,
    // Z_s = 0.3 Ω + 2·R_L, I_k1 = 0.95·230 V / Z_s (CLC/TR 50480: c_min = 0.95).
    [InlineData("fault-loop", "", "Z_s", 1.15228, "Ω")]
    [InlineData("fault-loop", "", "I_k1", 189.625, "A")]
    // B16 trips at I_a = 5·16 A = 80 A (IEC 60898-1): Z_s max = 218.5 V / 80 A, l max = (2.73125 − 0.3) Ω / (2·0.0213069 / 1.5) Ω/m.
    [InlineData("fault-loop", "", "l max", 85.580, "m")]
    // P₁ = 11 kW / 0.9, I_N = P₁ / (√3 · 400 V · 0.85), I_A = 7·I_N, star-delta a third of it.
    [InlineData("motor", "", "I_N", 20.7544, "A")]
    [InlineData("motor", "", "I_A direct", 145.281, "A")]
    [InlineData("motor", "", "I_A star-delta", 48.4269, "A")]
    // M = P / (2π·n) = 11 kW / (2π · 1460/60 1/s). n_s = 1500 1/min, so the slip is 40/1500.
    [InlineData("motor", "", "M", 71.9468, "N·m")]
    [InlineData("motor", "", "Slip", 2.66667, "%")]
    // Bridge: Û = √2·12 V − 2·0.7 V = 15.5706 V, ΔU = I / (2f·C) = 1 A / (100 Hz · 4700 µF), U mean = Û − ΔU/2.
    [InlineData("rectifier", "", "Û", 15.5706, "V")]
    [InlineData("rectifier", "", "ΔU (pp)", 2.12766, "V")]
    [InlineData("rectifier", "", "U mean", 14.5067, "V")]
    // 1500 1/min at 50 Hz is the synchronous speed of 4 poles, so the slip is 0 and not 50 % against 3000 1/min.
    [InlineData("motor", "speed=1500", "n_s", 1500, "1/min")]
    [InlineData("motor", "speed=1500", "Slip", 0, "%")]
    // C = I / (2f·ΔU) = 1 A / (100 Hz · 1 V) = 10 mF, shown in µF as on capacitors.
    [InlineData("rectifier", "ripple=1", "C needed", 10000, "µF")]
    // 4s2p of 3.6 V, 3 Ah: U = 14.4 V, C = 6 Ah, W = 86.4 Wh. I = P / (η·U) = 20 W / (0.9 · 14.4 V).
    [InlineData("battery", "", "Energy W", 86.4, "Wh")]
    [InlineData("battery", "", "I from the pack", 1.54321, "A")]
    // Brown, black, red, gold: 10 · 10² Ω ± 5 % (IEC 60062).
    [InlineData("color-code", "", "R", 1, "kΩ")]
    [InlineData("color-code", "", "R max", 1.05, "kΩ")]
    // Orange, orange, black, brown, brown: 330 · 10¹ Ω = 3.3 kΩ.
    [InlineData("color-code", "firstDigit=Orange&secondDigit=Orange&thirdDigit=Black&multiplier=Brown&tolerance=Brown", "R", 3.3, "kΩ")]
    public void TheCardShowsTheWorkedExample(string cardId, string inputs, string label, double expected, string unit)
    {
        IRenderedComponent<DynamicComponent> card = RenderCard(cardId);

        if (inputs.Length > 0)
        {
            LoadInputs(card, inputs);
        }

        (string value, string shownUnit) = FindRow(card, label);

        Assert.Equal(unit, shownUnit);
        double shown = double.Parse(value.Replace('−', '-'), CultureInfo.InvariantCulture);
        Assert.True(Math.Abs(shown - expected) <= Tolerance * Math.Abs(expected), $"{cardId} {label}: {value} {shownUnit}, expected {expected}");
    }

    [Fact]
    public void AnOpenPhaseWithoutCurrentHasNoAngle()
    {
        IRenderedComponent<DynamicComponent> card = RenderCard("unbalanced");

        Assert.Equal(("0", "A"), FindRow(card, "I_3"));
        Assert.DoesNotContain(card.FindAll(".result-group td.label"), cell => cell.TextContent.Trim() == "φI3");
    }

    [Fact]
    public void AnOverloadedTransformerIsAnError()
    {
        IRenderedComponent<DynamicComponent> card = RenderCard("transformer");

        LoadInputs(card, "loadFactor=100");

        Assert.Contains("far beyond", card.Find(".message").TextContent);
    }

    /// <summary>
    /// Coil parallel to C with L = 1 mH, C = 0.1 µF, R = 90 Ω: Q² = L/(R²C) − 1 = 0.235, so |Z(f₀)| = (1 + Q²)·R = 111 Ω
    /// lies less than 3 dB above |Z(0)| = R, and there is no lower corner to show.
    /// </summary>
    [Fact]
    public void AWeakCoilCircuitHasNoBand()
    {
        IRenderedComponent<DynamicComponent> card = RenderCard("resonance");

        LoadInputs(card, "circuit=CoilParallelCapacitor&resistance=90");

        Assert.Equal(111.111, double.Parse(FindRow(card, "Z at f₀").Value, CultureInfo.InvariantCulture), 1e-3);
        Assert.DoesNotContain(card.FindAll(".result-group td.label"), cell => cell.TextContent.Trim() == "f₁");
        Assert.Contains("no −3 dB band", card.Find(".message").TextContent);
    }

    /// <summary>
    /// Rows that show text instead of a number. The runtime is 86.4 Wh · 0.8 · 0.9 / 20 W = 3.1104 h = 3 h 6.6 min.
    /// 2.5 mm² lies between 14 AWG (2.08 mm²) and 13 AWG (2.62 mm²), and 13 AWG is nearer. 4.7 kΩ is yellow, violet,
    /// red with two digits. 4.75 kΩ needs three, so it is yellow, violet, green, brown. A TCR band needs three digits,
    /// so 4.7 kΩ becomes yellow, violet, black, brown. 4.7 is a value of E6.
    /// </summary>
    [Theory]
    [InlineData("battery", "", "Runtime", "3 h 7 min")]
    [InlineData("wire-gauge", "fromAwg=0&crossSection=2.5", "Nearest gauge", "13 AWG")]
    [InlineData("wire-gauge", "fromAwg=0&crossSection=2.5", "Gauge with at least A", "13 AWG")]
    [InlineData("color-code", "fromColors=0", "Bands", "Yellow, Violet, Red, Gold")]
    [InlineData("color-code", "fromColors=0&resistance=4.75&tolerance=Brown", "Bands", "Yellow, Violet, Green, Brown, Brown")]
    [InlineData("color-code", "fromColors=0&temperatureCoefficient=Brown", "Bands", "Yellow, Violet, Black, Brown, Gold, Brown")]
    [InlineData("color-code", "fromColors=0&tolerance=None", "Bands", "Yellow, Violet, Red")]
    [InlineData("color-code", "tolerance=None", "Tolerance", "±20 %")]
    [InlineData("color-code", "fromColors=0", "E series", "E6")]
    [InlineData("fault-loop", "", "Disconnection (I_k1 ≥ I_a)", "met")]
    [InlineData("fault-loop", "length=100", "Disconnection (I_k1 ≥ I_a)", "not met")]
    public void TheCardShowsTheText(string cardId, string inputs, string label, string expected)
    {
        IRenderedComponent<DynamicComponent> card = RenderCard(cardId);

        if (inputs.Length > 0)
        {
            LoadInputs(card, inputs);
        }

        Assert.Equal(expected, FindRow(card, label).Value);
    }

    /// <summary>
    /// 4.75 kΩ has three significant digits. Without a tolerance band the resistor has only two digit bands,
    /// so they round it to 4.8 kΩ, and the card says so.
    /// </summary>
    [Fact]
    public void AValueWithTooManyDigitsIsRounded()
    {
        IRenderedComponent<DynamicComponent> card = RenderCard("color-code");

        LoadInputs(card, "fromColors=0&resistance=4.75&tolerance=None");

        Assert.Equal("Yellow, Grey, Red", FindRow(card, "Bands").Value);
        Assert.Contains("4.8 kΩ", card.Find(".message").TextContent);
    }

    /// <summary>
    /// The TCR is the 6th band of IEC 60062, so it always follows a tolerance band.
    /// </summary>
    [Fact]
    public void ATemperatureBandWithoutAToleranceBandIsAnError()
    {
        IRenderedComponent<DynamicComponent> card = RenderCard("color-code");

        LoadInputs(card, "tolerance=None&temperatureCoefficient=Brown");

        Assert.StartsWith("A TCR band needs a tolerance band", card.Find(".message.error").TextContent);
    }

    /// <summary>
    /// Only resistors with three digit bands have a TCR band, and they always have a tolerance band.
    /// So the card warns about the two combinations that do not exist, but still reads the bands.
    /// </summary>
    [Theory]
    [InlineData("temperatureCoefficient=Brown", "A TCR band only exists on resistors with three digit bands.")]
    [InlineData("thirdDigit=Black&tolerance=None", "Resistors with three digit bands always have a tolerance band.")]
    public void ABandCombinationThatDoesNotExistGivesAWarning(string inputs, string warning)
    {
        IRenderedComponent<DynamicComponent> card = RenderCard("color-code");

        LoadInputs(card, inputs);

        Assert.Empty(card.FindAll(".message.error"));
        Assert.StartsWith(warning, card.Find(".message").TextContent);
    }

    /// <summary>
    /// After an error, the results of the last valid inputs stay greyed out. The field keeps the typed text.
    /// 100 m of 2.5 mm² copper at 20 °C is 100 m / (58 S·m/mm² · 2.5 mm²) = 689.655 mΩ.
    /// </summary>
    [Fact]
    public void AnErrorKeepsTheLastValidResultsGreyedOut()
    {
        IRenderedComponent<DynamicComponent> card = RenderCard("conductor-resistance");

        LoadInputs(card, "length=abc");

        Assert.StartsWith("The length is not a number.", card.Find(".message.error").TextContent);
        Assert.Single(card.FindAll(".results.stale"));
        Assert.Equal(("689.655", "mΩ"), FindRow(card, "R at θ"));
        Assert.Contains(card.FindAll("input"), input => input.GetAttribute("value") == "abc");

        LoadInputs(card, "length=50");

        Assert.Empty(card.FindAll(".results.stale"));
        Assert.Equal(("344.828", "mΩ"), FindRow(card, "R at θ"));
    }

    // Regression tests: each one guards against an error found while building or reviewing the app.

    /// <summary>
    /// Series splits a voltage and parallel splits a current. After the switch the card uses its own 100 mA and not the
    /// 12 V of the series mode as 12 A. 100 ∥ 220 ∥ 470 Ω = 59.9768 Ω, so P = I²·R = (0.1 A)² · 59.9768 Ω = 599.768 mW,
    /// and R1 takes I·R/R1 = 0.1 A · 59.9768 Ω / 100 Ω = 59.9768 mA.
    /// </summary>
    [Fact]
    public void TheSeriesCardDoesNotReadTheTotalVoltageAsACurrentInParallel()
    {
        IRenderedComponent<DynamicComponent> card = RenderCard("series-parallel");

        card.FindAll("select")[1].Change("true");

        (string power, string powerUnit) = FindRow(card, "P total");
        Assert.Equal("mW", powerUnit);
        Assert.Equal(599.768, double.Parse(power, CultureInfo.InvariantCulture), 1e-3);
        Assert.Equal(("59.9768", "mA"), FindRow(card, "I1"));
    }

    /// <summary>
    /// Six 6 Ω in parallel give 6 Ω / 6 = 1 Ω, and 0.1 Ω + 0.7 Ω give 0.8 Ω, which is 0.7999999999999999 Ω in floating point.
    /// Both already meet the target, so no part is missing. Before, the card offered a missing part of about 9e15 Ω or 1e-16 Ω.
    /// </summary>
    [Theory]
    [InlineData("parallel=1&partUnit=Ω&part1=6&part2=6&part3=6&part4=6&part5=6&part6=6&target=1")]
    [InlineData("parallel=0&partUnit=Ω&part1=0.1&part2=0.7&part3=&target=0.8")]
    public void PartsThatAlreadyGiveTheTargetNeedNoMissingPart(string inputs)
    {
        IRenderedComponent<DynamicComponent> card = RenderCard("series-parallel");

        LoadInputs(card, inputs);

        Assert.Contains("already give the target", card.Find(".message").TextContent);
        Assert.DoesNotContain(card.FindAll(".result-group td.label"), cell => cell.TextContent.Trim() == "Missing R");
    }

    /// <summary>
    /// 10 mH in series with a target of 15 mH misses L = 15 mH − 10 mH = 5 mH. Inductors come in E12, whose neighbours
    /// are 4.7 and 5.6. 5 / 4.7 = 1.064 is closer than 5.6 / 5 = 1.12, so the card offers 4.7 mH and not the 5.1 mH of E24.
    /// </summary>
    [Fact]
    public void AnInductorIsMatchedFromE12AndNotFromE24()
    {
        IRenderedComponent<DynamicComponent> card = RenderCard("series-parallel");

        LoadInputs(card, "kind=Inductor&partUnit=mH&part1=10&part2=&part3=&target=15");

        Assert.Equal(("5", "mH"), FindRow(card, "Missing L"));
        Assert.Equal(("4.7", "mH"), FindRow(card, "Nearest E12"));
    }

    /// <summary>
    /// Each quantity keeps its own field. Switching from U and I to U and R uses the 24 Ω of the resistance field
    /// and does not read the 500 of the current field as 500 Ω. I = U/R = 12 V / 24 Ω = 500 mA, P = U·I = 6 W.
    /// </summary>
    [Fact]
    public void TheOhmsLawCardKeepsTheResistanceWhenThePairChanges()
    {
        IRenderedComponent<DynamicComponent> card = RenderCard("ohms-law");

        card.Find("select").Change("VoltageResistance");

        Assert.Equal(("500", "mA"), FindRow(card, "I"));
        Assert.Equal(("24", "Ω"), FindRow(card, "R"));
        Assert.Equal(("6", "W"), FindRow(card, "P"));
    }

    /// <summary>
    /// An input below 1e-300 in magnitude is rejected like a typo, because its products and squares round to zero.
    /// Before, U = 1e-320 V gave G = 1/R = ∞ S. 1e-299 pF is 1e-311 F, which the unit conversion rejects in the same way.
    /// </summary>
    [Theory]
    [InlineData("ohms-law", "voltage=1e-320", "The voltage is not a number.")]
    [InlineData("resonance", "capacitance=1e-299&capacitanceUnit=pF", InputReader.RangeMessage)]
    public void AnInputBelow1e300IsRejected(string cardId, string inputs, string message)
    {
        IRenderedComponent<DynamicComponent> card = RenderCard(cardId);

        LoadInputs(card, inputs);

        Assert.StartsWith(message, card.Find(".message.error").TextContent);
        Assert.DoesNotContain(card.FindAll(".result-group .value"), cell => cell.TextContent.Contains('∞'));
    }

    /// <summary>
    /// A dimmer at α = 179.999° conducts for θ = 0.001° = π/180000. With x − sin x ≈ x³/6 for x = 2θ,
    /// U/Û = √((2θ − sin 2θ)/(4π)) = √(θ³/(3π)) = 2.37509e-8, so U = 325 V · 2.37509e-8 = 7.71905 µV.
    /// The rectified mean is (1 − cos θ)/π ≈ θ²/(2π), so F = 2·√(π/(3θ)) = 2·√60000 = 489.898.
    /// The peak is Û·sin θ, so C = sin θ / √(θ³/(3π)) = √(3π/θ) = √540000 = 734.847.
    /// The textbook form 1 − α/π + sin 2α/(2π) cancels here and gave 7.51527 µV.
    /// </summary>
    [Fact]
    public void TheDimmerNear180DegreesKeepsItsSmallRms()
    {
        IRenderedComponent<DynamicComponent> card = RenderCard("rms");

        LoadInputs(card, "shape=PhaseControlledSine&firingAngle=179.999");

        (string rms, string rmsUnit) = FindRow(card, "U (RMS)");
        Assert.Equal("µV", rmsUnit);
        Assert.Equal(7.71905, double.Parse(rms, CultureInfo.InvariantCulture), 1e-4);
        Assert.Equal(489.898, double.Parse(FindRow(card, "Form factor F").Value, CultureInfo.InvariantCulture), 1e-3);
        Assert.Equal(734.847, double.Parse(FindRow(card, "Crest factor C").Value, CultureInfo.InvariantCulture), 1e-3);
    }

    /// <summary>
    /// The distortion does not depend on the scale. With I₁ = 1e-170 A the squares of the currents would underflow to zero.
    /// The default harmonics are 30, 15, 8 and 4 % of I₁: THD_F = √(0.3² + 0.15² + 0.08² + 0.04²) = √0.1205 = 34.7131 %,
    /// I/I₁ = √1.1205 = 1.058537, THD_R = 0.347131 / 1.058537 = 32.7934 %, I₁/I = 0.944700. Before, THD_F showed 0 %.
    /// </summary>
    [Fact]
    public void TinyCurrentsKeepTheirDistortion()
    {
        IRenderedComponent<DynamicComponent> card = RenderCard("harmonics");

        LoadInputs(card, "fundamental=1e-170&currentUnit=A");

        Assert.Equal(34.7131, double.Parse(FindRow(card, "THD_F").Value, CultureInfo.InvariantCulture), 1e-3);
        Assert.Equal(32.7934, double.Parse(FindRow(card, "THD_R").Value, CultureInfo.InvariantCulture), 1e-3);
        Assert.Equal(0.944700, double.Parse(FindRow(card, "I₁/I").Value, CultureInfo.InvariantCulture), 1e-5);
    }

    /// <summary>
    /// Each mode keeps its own values. The default amperes are 3, 1.5, 0.8 and 0.4 A on I₁ = 10 A, the same spectrum as
    /// the default percentages. So THD_F stays 34.7131 % after the switch, and 30 % is not read as 30 A, which would give 347 %.
    /// </summary>
    [Fact]
    public void TheHarmonicsCardDoesNotReadPercentAsAmpere()
    {
        IRenderedComponent<DynamicComponent> card = RenderCard("harmonics");

        card.FindAll("select")[1].Change("false");

        Assert.Equal(34.7131, double.Parse(FindRow(card, "THD_F").Value, CultureInfo.InvariantCulture), 1e-3);
    }

    /// <summary>
    /// cos φ₁ = 0 is a purely reactive fundamental, for example a choke. λ = (I₁/I)·cos φ₁ = 0, P = 0 and
    /// Q₁ = U·I₁ = 230 V · 10 A = 2.3 kvar. Before, the card rejected cos φ₁ = 0 and left out the power rows.
    /// </summary>
    [Fact]
    public void APurelyReactiveFundamentalHasAPowerFactorOfZero()
    {
        IRenderedComponent<DynamicComponent> card = RenderCard("harmonics");

        LoadInputs(card, "displacementFactor=0");

        Assert.Equal("", card.Find(".message").TextContent.Trim());
        Assert.Equal(("0", ""), FindRow(card, "λ = P/S"));
        Assert.Equal(("2.3", "kvar"), FindRow(card, "Q₁"));
    }

    /// <summary>
    /// The distortion power counts the DC part as well: D = U·√(I₀² + ΣI_n²). With I₀ = 5 A and no harmonics,
    /// D = 230 V · 5 A = 1.15 kvar. The formula line used to leave out I₀.
    /// </summary>
    [Fact]
    public void TheDistortionPowerCountsTheDcPart()
    {
        IRenderedComponent<DynamicComponent> card = RenderCard("harmonics");

        LoadInputs(card, "dcPart=5&harmonicPercent1=&harmonicPercent2=&harmonicPercent3=&harmonicPercent4=");

        Assert.Equal(("1.15", "kvar"), FindRow(card, "D"));
        Assert.Contains("D = U·√(I₀² + ΣI", card.Find(".formula").TextContent);
    }

    /// <summary>
    /// Series RLC with R = 10 GΩ, L = 1 mH, C = 100 nF: Q = √(L/C)/R = 100 Ω / 10 GΩ = 1e-8.
    /// The lower corner is ω₁ ≈ ω₀²/(2α) = 1/(R·C), so f₁ = 1 / (2π · 1e10 Ω · 1e-7 F) = 159.155 µHz.
    /// The form f₀·(√(1 + 1/(4Q²)) − 1/(2Q)) cancels here and gave 118.58 µHz.
    /// </summary>
    [Fact]
    public void AStronglyDampedSeriesCircuitKeepsItsLowerCorner()
    {
        IRenderedComponent<DynamicComponent> card = RenderCard("resonance");

        LoadInputs(card, "resistance=1e10&resistanceUnit=Ω");

        (string corner, string cornerUnit) = FindRow(card, "f₁");
        Assert.Equal("µHz", cornerUnit);
        Assert.Equal(159.155, double.Parse(corner, CultureInfo.InvariantCulture), 1e-3);
    }

    /// <summary>
    /// The coil circuit with R = 10 Ω, L = 1 mH, C = 100 nF is in phase at f₀ = 1/(2π)·√(1/(L·C) − R²/L²)
    /// = √(1e10 − 1e8) / (2π) 1/s = 15.8357 kHz, below the 15.9155 kHz of 1/(2π·√(L·C)). The formula line used to name
    /// only the lossless formula.
    /// </summary>
    [Fact]
    public void TheCoilCircuitNamesTheFormulaOfItsOwnResonance()
    {
        IRenderedComponent<DynamicComponent> card = RenderCard("resonance");

        LoadInputs(card, "circuit=CoilParallelCapacitor");

        Assert.Equal(("15.8357", "kHz"), FindRow(card, "f₀"));
        Assert.Equal(("15.9155", "kHz"), FindRow(card, "f₀ lossless"));
        Assert.Contains("R²/L²", card.Find(".formula").TextContent);
    }

    /// <summary>
    /// f_c = 1/(2π · 1 kΩ · 100 nF) = 1.59155 kHz. At f = 1e300 kHz, n = f/f_c = 6.28319e299, and the gain is
    /// −20·lg n − 10·lg(1 + 1/n²) = −20 · 299.798 dB = −5995.96 dB. Before, n² overflowed and the optional frequency
    /// wiped out every result with the range message.
    /// </summary>
    [Fact]
    public void AFilterFarAboveItsCornerKeepsItsResults()
    {
        IRenderedComponent<DynamicComponent> card = RenderCard("filter-bode");

        LoadInputs(card, "frequency=1e300&frequencyUnit=kHz");

        Assert.Equal(("1.59155", "kHz"), FindRow(card, "f_c"));
        (string gain, string gainUnit) = FindRow(card, "Gain");
        Assert.Equal("dB", gainUnit);
        Assert.Equal(-5995.96, double.Parse(gain.Replace('−', '-'), CultureInfo.InvariantCulture), 1e-2);
    }

    /// <summary>
    /// In (R + L) ∥ C with R and L left empty, the coil branch is left out and only C remains:
    /// Z = 1/(jωC) = −j / (2π · 50 Hz · 220 µF) = −j14.4686 Ω. Before, the empty branch was a short circuit with Z = 0.
    /// </summary>
    [Fact]
    public void ACapacitorAloneInTheCoilCircuitIsNotAShortCircuit()
    {
        IRenderedComponent<DynamicComponent> card = RenderCard("impedance");

        LoadInputs(card, "circuit=CoilParallelCapacitor&resistance=&inductance=");

        Assert.Equal(("14.4686", "Ω"), FindRow(card, "|Z|"));
        Assert.Equal(-90, double.Parse(FindRow(card, "φ_Z").Value.Replace('−', '-'), CultureInfo.InvariantCulture), 1e-2);
        Assert.DoesNotContain("shorts", card.Find(".message").TextContent);
    }

    /// <summary>
    /// L = 1 H parallel to C = 0.025330295910584444 F resonates at f₀ = 1/(2π·√(L·C)) = 1 Hz, and at exactly 1 Hz the
    /// admittances −j/(ωL) and jωC cancel in floating point too. The impedance is infinite, and the card says so
    /// instead of giving the range message.
    /// </summary>
    [Fact]
    public void AnExactParallelResonanceIsNamedAsSuch()
    {
        IRenderedComponent<DynamicComponent> card = RenderCard("impedance");

        LoadInputs(card, "circuit=Parallel&frequency=1&frequencyUnit=Hz&resistance=&inductance=1&inductanceUnit=H&capacitance=0.025330295910584444&capacitanceUnit=F");

        Assert.Contains("exactly at parallel resonance", card.Find(".message.error").TextContent);
    }

    /// <summary>
    /// 1e200 ∥ 1e200 = 1e200 / 2 = 5e199. The form z₁·z₂ / (z₁ + z₂) overflowed in the product 1e400 and gave the
    /// range message, so the card uses 1/(1/z₁ + 1/z₂).
    /// </summary>
    [Fact]
    public void ALargeParallelConnectionDoesNotOverflow()
    {
        IRenderedComponent<DynamicComponent> card = RenderCard("phasor");

        LoadInputs(card, "operation=Parallel&firstNumberForm=Cartesian&firstNumber=1e200&firstNumberSecond=0&secondNumberForm=Cartesian&secondNumber=1e200&secondNumberSecond=0");

        Assert.Equal(5e199, double.Parse(FindRow(card, "|z|").Value, CultureInfo.InvariantCulture), 1e194);
    }

    /// <summary>
    /// Results that overflow are never shown as ∞ or NaN. The card gives the range message instead.
    /// |1.5e308 + j1.5e308| = 2.1e308 is above the largest double. A charge time of 2e300 Ah · 0.8 / 1e-300 A overflows
    /// in a text row, which has no guard of its own. At U = 1e-170 V the apparent power 3·U_ph²/|Z| underflows to 0,
    /// so cos φ = P/S would be 0/0.
    /// </summary>
    [Theory]
    [InlineData("phasor", "firstNumber=1.5e308&firstNumberSecond=1.5e308")]
    [InlineData("battery", "cellCapacity=1e300&chargeCurrent=1e-300")]
    [InlineData("three-phase", "lineVoltage=1e-170")]
    public void AResultThatOverflowsShowsTheRangeMessage(string cardId, string inputs)
    {
        IRenderedComponent<DynamicComponent> card = RenderCard(cardId);

        LoadInputs(card, inputs);

        Assert.Equal(InputReader.RangeMessage, card.Find(".message.error").TextContent.Trim());
        Assert.DoesNotContain(card.FindAll(".result-group .value"), cell => cell.TextContent.Contains('∞') || cell.TextContent.Contains("NaN"));
    }

    /// <summary>
    /// 10∠270° and 10∠−90° are the same capacitor, −j10 Ω. cos 270° gives −1.8e-16 in floating point, which the
    /// passivity check read as a negative real part, and cos(−90°) showed P as 0.98 pW. In star at 400 V,
    /// Q = 3·(400 V/√3)² · (−10 Ω) / (10 Ω)² = −16 kvar and P = 0.
    /// </summary>
    [Theory]
    [InlineData("270")]
    [InlineData("-90")]
    public void APolarCapacitorIsAPassiveLoadWithoutActivePower(string angle)
    {
        IRenderedComponent<DynamicComponent> card = RenderCard("three-phase");

        LoadInputs(card, $"impedanceForm=Polar&impedance=10&impedanceSecond={angle}");

        Assert.Equal(("0", "W"), FindRow(card, "P"));
        (string reactive, string reactiveUnit) = FindRow(card, "Q");
        Assert.Equal("kvar", reactiveUnit);
        Assert.Equal(-16, double.Parse(reactive.Replace('−', '-'), CultureInfo.InvariantCulture), 1e-3);
    }

    /// <summary>
    /// Star with neutral at 400 V, Z₁ = j10 Ω, Z₂ = −j10 Ω, L3 open. I₁ = 230.94 V∠0° / j10 Ω = 23.094 A∠−90° and
    /// I₂ = 230.94 V∠−120° / (−j10 Ω) = 23.094 A∠−30°. Their sum is I_N = 2 · 23.094 A · cos 30° = 40 A, more than either line.
    /// Q₁ = +5333.3 var and Q₂ = −5333.3 var cancel, so Q total is 0.
    /// </summary>
    [Fact]
    public void ANeutralThatCarriesMoreThanTheLinesGivesAWarning()
    {
        IRenderedComponent<DynamicComponent> card = RenderCard("unbalanced");

        LoadInputs(card, "connection=StarWithNeutral&impedance1Form=Cartesian&impedance1=0&impedance1Second=10&impedance2Form=Cartesian&impedance2=0&impedance2Second=-10&impedance3=&impedance3Second=");

        Assert.Equal(40, double.Parse(FindRow(card, "I_N").Value, CultureInfo.InvariantCulture), 1e-3);
        Assert.Contains("neutral carries more current", card.Find(".message").TextContent);
        Assert.Equal(("0", "var"), FindRow(card, "Q total"));
    }

    /// <summary>
    /// Powers that cancel are 0 and not rounding noise. Delta with Z₁₂ = j10 Ω and Z₂₃ = −j10 Ω at 400 V takes
    /// Q = (400 V)²/10 Ω = +16 kvar and −16 kvar, which showed −3.6 pvar. Star without neutral with j10 Ω and
    /// −j10.0000001 Ω in series across 400 V carries about 4e9 A, but L and C take no active power. U·I* gave 8.192 kW.
    /// </summary>
    [Theory]
    [InlineData("connection=Delta&impedance12Form=Cartesian&impedance12=0&impedance12Second=10&impedance23Form=Cartesian&impedance23=0&impedance23Second=-10&impedance31=&impedance31Second=", "Q total", "var")]
    [InlineData("connection=StarWithoutNeutral&impedance1Form=Cartesian&impedance1=0&impedance1Second=10&impedance2Form=Cartesian&impedance2=0&impedance2Second=-10.0000001&impedance3=&impedance3Second=", "P total", "W")]
    public void PowersThatCancelAreShownAsZero(string inputs, string label, string unit)
    {
        IRenderedComponent<DynamicComponent> card = RenderCard("unbalanced");

        LoadInputs(card, inputs);

        Assert.Equal(("0", unit), FindRow(card, label));
    }

    /// <summary>
    /// L = 10 mH and C = 1 µF give ω₀ = 1e4 1/s and R = 2·√(L/C) = 200 Ω for ζ = 1. R = 199.9996 Ω gives ζ = 0.999998,
    /// barely underdamped with no visible overshoot. Critically damped, u_C reaches 98 % where (1 + ω₀t)·e^(−ω₀t) = 0.02,
    /// at ω₀t = 5.83392, so t = 583.392 µs. The envelope bound of the underdamped case gave 1.01267 ms.
    /// </summary>
    [Fact]
    public void TheSettlingTimeJustBelowCriticalDampingIsNotTheEnvelope()
    {
        IRenderedComponent<DynamicComponent> card = RenderCard("rlc-step");

        LoadInputs(card, "resistance=199.9996&resistanceUnit=Ω");

        (string settling, string settlingUnit) = FindRow(card, "Settling ±2 %");
        Assert.Equal("µs", settlingUnit);
        Assert.Equal(583.392, double.Parse(settling, CultureInfo.InvariantCulture), 0.05);
    }

    /// <summary>
    /// With U = 0 and the default start voltage u_C(0) = 0, the step U − u_C(0) is zero and nothing is switched.
    /// The damping ζ = (R/2)·√(C/L) = 10 Ω · 0.01 = 0.1 still holds, but an overshoot of 72.9 % or a rise time of 0 s
    /// would be meaningless.
    /// </summary>
    [Fact]
    public void AStepOfZeroVoltShowsNoResponse()
    {
        IRenderedComponent<DynamicComponent> card = RenderCard("rlc-step");

        LoadInputs(card, "voltage=0");

        Assert.Equal(("0.1", ""), FindRow(card, "ζ"));
        Assert.DoesNotContain(card.FindAll(".result-group td.label"), cell => cell.TextContent.Trim() == "Overshoot");
        Assert.Contains("U equals the start voltage", card.Find(".message").TextContent);
    }

    /// <summary>
    /// A step of −10 V with ζ = 0.1 swings to −10 V · (1 + e^(−π·0.1/√0.99)) = −10 V · 1.729248 = −17.2925 V.
    /// That is a minimum, so the row is the peak and not the maximum.
    /// </summary>
    [Fact]
    public void ANegativeStepShowsItsPeakAndNotAMaximum()
    {
        IRenderedComponent<DynamicComponent> card = RenderCard("rlc-step");

        LoadInputs(card, "voltage=-10");

        (string peak, string peakUnit) = FindRow(card, "u_C peak");
        Assert.Equal("V", peakUnit);
        Assert.Equal(-17.2925, double.Parse(peak.Replace('−', '-'), CultureInfo.InvariantCulture), 1e-4);
    }

    /// <summary>
    /// The target voltage of R + C and the target current of R + L have their own fields. So 11.4 V does not become a
    /// target of 11.4 A after the switch. Back in R + C, τ = 10 kΩ · 100 µF = 1 s and u_C = 12 V · (1 − e^(−t/τ)) reaches
    /// 11.4 V at t = τ·ln(12 / 0.6) = ln 20 s = 2.99573 s.
    /// </summary>
    [Fact]
    public void TheSwitchingCardDoesNotReadATargetVoltageAsATargetCurrent()
    {
        IRenderedComponent<DynamicComponent> card = RenderCard("rc-rl");
        LoadInputs(card, "targetVoltage=11.4");

        Assert.Equal(("2.99573", "s"), FindRow(card, "Time to target"));

        card.Find("select").Change("Rl");

        Assert.DoesNotContain(card.FindAll(".result-group td.label"), cell => cell.TextContent.Trim() == "Time to target");
        Assert.Equal("", card.Find(".message").TextContent.Trim());

        card.Find("select").Change("Rc");

        Assert.Equal(("2.99573", "s"), FindRow(card, "Time to target"));
    }

    /// <summary>
    /// τ = 1 s, so t = 100 s lies far beyond the 20τ of the chart, and its dot would vanish without notice.
    /// The value still holds: u_C = 12 V · (1 − e^(−100)) = 12 V.
    /// </summary>
    [Fact]
    public void ATimeBeyondTheChartGivesAWarning()
    {
        IRenderedComponent<DynamicComponent> card = RenderCard("rc-rl");

        LoadInputs(card, "time=100&timeUnit=s");

        Assert.Equal(("12", "V"), FindRow(card, "u_C(t)"));
        Assert.Contains("beyond 20τ", card.Find(".message").TextContent);
    }

    /// <summary>
    /// An ideal motor with η = 100 % is a common textbook case. I_N = P / (√3·U·cos φ) = 11 kW / (√3 · 400 V · 0.85)
    /// = 18.6790 A, and the losses are 0 W. Before, the card rejected 100 %.
    /// </summary>
    [Fact]
    public void AMotorWithFullEfficiencyIsAccepted()
    {
        IRenderedComponent<DynamicComponent> card = RenderCard("motor");

        LoadInputs(card, "efficiency=100");

        Assert.Equal(("18.679", "A"), FindRow(card, "I_N"));
        Assert.Equal(("0", "W"), FindRow(card, "Losses"));
    }

    /// <summary>
    /// The torque M = P / (2π·n) = 11 kW / (2π · 1460/60 1/s) = 11000 W / 152.891 1/s = 71.9468 N·m needs no frequency.
    /// So an empty f only drops the slip.
    /// </summary>
    [Fact]
    public void TheTorqueStaysWithoutAFrequency()
    {
        IRenderedComponent<DynamicComponent> card = RenderCard("motor");

        LoadInputs(card, "frequency=");

        Assert.Equal(("71.9468", "N·m"), FindRow(card, "M"));
        Assert.DoesNotContain(card.FindAll(".result-group td.label"), cell => cell.TextContent.Trim() == "Slip");
    }

    /// <summary>
    /// 1100 1/min at 50 Hz lies below n_s = 1500 1/min, so the slip is (1500 − 1100) / 1500 = 26.6667 %.
    /// That is far above the few percent of induction motors, so f is probably wrong, and the card says so.
    /// </summary>
    [Fact]
    public void ASlipFarAboveInductionMotorsGivesAWarning()
    {
        IRenderedComponent<DynamicComponent> card = RenderCard("motor");

        LoadInputs(card, "speed=1100");

        Assert.Equal(("26.6667", "%"), FindRow(card, "Slip"));
        Assert.Contains("far above", card.Find(".message").TextContent);
    }

    /// <summary>
    /// Black, black and any multiplier give 0 · 10 + 0 = 0 Ω. The card names this case. Before, the search for the
    /// E series failed on 0 and gave the range message.
    /// </summary>
    [Fact]
    public void AllBlackDigitBandsAreZeroOhmAndNotARangeError()
    {
        IRenderedComponent<DynamicComponent> card = RenderCard("color-code");

        LoadInputs(card, "firstDigit=Black&secondDigit=Black");

        Assert.StartsWith("All digit bands are black, so the value is 0 Ω.", card.Find(".message.error").TextContent);
    }

    /// <summary>
    /// A bridge on 12 V gives Û = √2 · 12 V − 2 · 0.7 V = 15.5706 V. A wanted ΔU of 20 V is above Û, so the capacitor would
    /// empty within one ripple period. Before, the card offered C = I / (2f·ΔU) = 1 A / (100 Hz · 20 V) = 500 µF.
    /// </summary>
    [Fact]
    public void AWantedRippleAboveThePeakGivesNoCapacitor()
    {
        IRenderedComponent<DynamicComponent> card = RenderCard("rectifier");

        LoadInputs(card, "ripple=20");

        Assert.Contains("not below Û", card.Find(".message").TextContent);
        Assert.DoesNotContain(card.FindAll(".result-group td.label"), cell => cell.TextContent.Trim() == "C needed");
    }

    /// <summary>
    /// The load power and the load current have their own fields. So the 20 W are not read as 20 A after the switch.
    /// The default current is 1.5 A, and the runtime is C·DoD / I = 6 Ah · 0.8 / 1.5 A = 3.2 h = 3 h 12 min.
    /// </summary>
    [Fact]
    public void TheBatteryCardDoesNotReadTheLoadPowerAsACurrent()
    {
        IRenderedComponent<DynamicComponent> card = RenderCard("battery");

        // The chemistry select comes first, so the load select is found by its options.
        card.FindAll("select").Single(select => select.TextContent.Contains("Power P")).Change("false");

        Assert.Equal(("1.5", "A"), FindRow(card, "I from the pack"));
        Assert.Equal("3 h 12 min", FindRow(card, "Runtime").Value);
    }

    /// <summary>
    /// T_a = 160 °C lies above T_j,max = 150 °C, so the junction cannot dissipate any power: P_max = (150 − 160) K / 6 K/W
    /// is below zero and shows as 0 W. The cause is the ambient temperature and not the thermal resistances.
    /// </summary>
    [Fact]
    public void AnAmbientAboveTheJunctionLimitNamesTheAmbient()
    {
        IRenderedComponent<DynamicComponent> card = RenderCard("thermal");

        LoadInputs(card, "ambientTemperature=160");

        string message = card.Find(".message").TextContent;
        Assert.Contains("ambient temperature is at or above", message);
        Assert.DoesNotContain("alone are too high", message);
        Assert.Equal(("0", "W"), FindRow(card, "P_max at T_jmax"));
    }

    /// <summary>
    /// Without a core path there is no core whose permeability the gap could lower, so µ_e is left out instead of showing 0.
    /// The gap alone gives L = µ₀·N²·A/δ = 4π·10⁻⁷ H/m · 200² · 100 mm² / 0.5 mm = 10.0531 mH.
    /// </summary>
    [Fact]
    public void AGapWithoutCoreShowsNoEffectivePermeability()
    {
        IRenderedComponent<DynamicComponent> card = RenderCard("magnetic-circuit");

        LoadInputs(card, "corePath=0");

        Assert.Equal(("10.0531", "mH"), FindRow(card, "L"));
        Assert.DoesNotContain(card.FindAll(".result-group td.label"), cell => cell.TextContent.Trim() == ShownText("µ_e"));
    }

    /// <summary>
    /// A_L = 1000 nH and a wanted 1 nH need N = √(1 nH / 1000 nH) = 0.0316228 turns. One whole turn gives 1 µH,
    /// 1000 times the wanted value, so the card warns instead of silently showing N = 1.
    /// </summary>
    [Fact]
    public void ATooSmallInductanceWarnsThatOneTurnIsTooMuch()
    {
        IRenderedComponent<DynamicComponent> card = RenderCard("inductor");

        LoadInputs(card, "shape=InductanceFactor&fromTurns=0&inductanceFactor=1000&inductanceFactorUnit=nH&inductance=1&inductanceUnit=nH");

        Assert.Equal(("0.0316228", ""), FindRow(card, "N exact"));
        Assert.Equal(("1", "µH"), FindRow(card, "L with N whole"));
        Assert.Contains("deviates", card.Find(".message").TextContent);
    }

    /// <summary>
    /// A pulse with D = 100 % is pure DC, so its fundamental is exactly 0. A dimmer at α = 0° is a full sine, so its THD is 0.
    /// Rounding gave 7.8e-4 pV and 2.1e-6 %.
    /// </summary>
    [Theory]
    [InlineData("shape=Pulse&duty=100", "Û₁", "V")]
    [InlineData("shape=PhaseControlledSine&firingAngle=0", "THD", "%")]
    public void RoundingNoiseInTheFourierSeriesIsShownAsZero(string inputs, string label, string unit)
    {
        IRenderedComponent<DynamicComponent> card = RenderCard("fourier");

        LoadInputs(card, inputs);

        Assert.Equal(("0", unit), FindRow(card, label));
    }

    /// <summary>
    /// U₀ = −12 V is not a source the card can model, and it says so in its own words. Before, the core rejected it,
    /// and the card only showed the range message.
    /// </summary>
    [Fact]
    public void ANegativeOpenCircuitVoltageGetsItsOwnMessage()
    {
        IRenderedComponent<DynamicComponent> card = RenderCard("thevenin");

        LoadInputs(card, "openCircuitVoltage=-12");

        Assert.Equal("The open-circuit voltage must be greater than zero.", card.Find(".message.error").TextContent.Trim());
    }

    /// <summary>
    /// A total of 1e302 MΩ = 1e308 Ω makes the search for a pair overflow, which only concerns the design. The analysis
    /// keeps U_out = 12 V · 4.7 kΩ / 14.7 kΩ = 3.83673 V.
    /// </summary>
    [Fact]
    public void AnExtremeDesignTotalKeepsTheDividerAnalysis()
    {
        IRenderedComponent<DynamicComponent> card = RenderCard("voltage-divider");

        LoadInputs(card, "total=1e302&totalUnit=MΩ");

        Assert.Empty(card.FindAll(".message.error"));
        Assert.Equal(("3.83673", "V"), FindRow(card, "U_out"));
        Assert.Equal(InputReader.RangeMessage, card.FindAll(".message")[1].TextContent.Trim());
    }

    /// <summary>
    /// The design of the divider uses only U_in, the wanted 3.3 V (ratio 0.275) and the total. So R2 = 0 in the analysis
    /// gives an error there, and the design still shows its pair.
    /// </summary>
    [Fact]
    public void AnInvalidAnalysisInputKeepsTheDividerDesign()
    {
        IRenderedComponent<DynamicComponent> card = RenderCard("voltage-divider");

        LoadInputs(card, "lowerResistance=0");

        Assert.Contains("R2", card.Find(".message.error").TextContent);
        Assert.Contains(card.FindAll(".result-group td.label"), cell => cell.TextContent.Trim() == "Cross current");
    }

    /// <summary>
    /// The winding section has its own inputs. With 1.2 Ω at 20 °C and 1.5 Ω warm, copper with T₀ = 1/α − 20 °C = 234.453 K
    /// gives Δθ = (R₂/R₁ − 1)·(T₀ + θ₁) = 0.25 · 254.453 K = 63.6132 K, so θ₂ = 83.6132 °C.
    /// Before, an empty length above also emptied this section.
    /// </summary>
    [Fact]
    public void TheWindingSectionStaysWhenTheMainInputsFail()
    {
        IRenderedComponent<DynamicComponent> card = RenderCard("conductor-resistance");

        LoadInputs(card, "length=");

        Assert.NotEmpty(card.FindAll(".message.error"));
        Assert.Equal(83.6132, double.Parse(FindRow(card, "θ₂ warm").Value, CultureInfo.InvariantCulture), 1e-3);
    }

    /// <summary>
    /// 100 m of 1.5 mm² gives Z_s = 0.3 Ω + 2 · 0.0213069 Ω·mm²/m · 100 m / 1.5 mm² = 3.14092 Ω and I_k1 = 218.5 V / 3.14092 Ω
    /// = 69.6 A, below 5·16 A for B16 and 10·16 A for C16. A B curve is advised only when it is not already chosen.
    /// </summary>
    [Theory]
    [InlineData("B", false)]
    [InlineData("C", true)]
    public void TheFaultLoopAdvisesABCurveOnlyForOtherCurves(string curve, bool isAdvised)
    {
        IRenderedComponent<DynamicComponent> card = RenderCard("fault-loop");

        LoadInputs(card, $"length=100&curve={curve}");

        Assert.Equal("not met", FindRow(card, "Disconnection (I_k1 ≥ I_a)").Value);
        Assert.Equal(isAdvised, card.Find(".message").TextContent.Contains("a B curve"));
    }

    // Review DC: tests for the review findings of the DC cards.

    /// <summary>
    /// A −12 V rail on 10 kΩ over 4.7 kΩ gives U_out = −12 V · 4.7/14.7 = −3.83673 V and I_in = −12 V / 14.7 kΩ = −816.327 µA.
    /// The design for −3.3 V uses the ratio 0.275 like +3.3 V from +12 V, so its cross current is negative too.
    /// </summary>
    [Fact]
    public void TheDividerWorksOnANegativeRail()
    {
        IRenderedComponent<DynamicComponent> card = RenderCard("voltage-divider");

        LoadInputs(card, "inputVoltage=-12&wanted=-3.3");

        Assert.Empty(card.FindAll(".message.error"));
        Assert.Equal(("−3.83673", "V"), FindRow(card, "U_out"));
        Assert.Equal(("−816.327", "µA"), FindRow(card, "I_in"));
        Assert.StartsWith("−", FindRow(card, "Cross current").Value);
    }

    /// <summary>
    /// At U_in = 0 the output is 0 V, and the load still lowers it by −R_i / (R_i + R_L) = −3197.28 Ω / 7897.28 Ω
    /// = −40.4858 %. Before, this row was 0/0. The design has no ratio for 0 V and says so.
    /// </summary>
    [Fact]
    public void TheDividerAtZeroInputKeepsTheLoadDeviation()
    {
        IRenderedComponent<DynamicComponent> card = RenderCard("voltage-divider");

        LoadInputs(card, "inputVoltage=0&loadResistance=4.7");

        Assert.Equal("0", FindRow(card, "U_out").Value);
        double deviation = double.Parse(FindRow(card, "Change by R_L").Value.Replace('−', '-'), CultureInfo.InvariantCulture);
        Assert.Equal(-40.4858, deviation, 1e-3);
        Assert.Contains("between zero and the input voltage", card.FindAll(".message")[1].TextContent);
    }

    /// <summary>
    /// A small cell at 3.9 V with 100 mA and 3.7 V with 500 mA: R_i = 0.2 V / 0.4 A = 500 mΩ and U₀ = 3.9 V + 0.5 Ω · 0.1 A = 3.95 V.
    /// Before, the two load points only took V and A.
    /// </summary>
    [Fact]
    public void TheTwoLoadPointsTakeMilliampere()
    {
        IRenderedComponent<DynamicComponent> card = RenderCard("thevenin");

        LoadInputs(card, "known=TwoLoads&firstVoltage=3.9&firstCurrent=100&firstCurrentUnit=mA&secondVoltage=3.7&secondCurrent=500&secondCurrentUnit=mA");

        Assert.Equal(("500", "mΩ"), FindRow(card, "R_i"));
        Assert.Equal(("3.95", "V"), FindRow(card, "U₀"));
    }

    /// <summary>
    /// The target takes the unit of the parts, so its label names the symbol of the chosen kind.
    /// </summary>
    [Theory]
    [InlineData("Resistor", "Target R (optional)")]
    [InlineData("Inductor", "Target L (optional)")]
    [InlineData("Capacitor", "Target C (optional)")]
    public void TheTargetLabelFollowsTheKindOfParts(string kind, string label)
    {
        IRenderedComponent<DynamicComponent> card = RenderCard("series-parallel");

        LoadInputs(card, $"kind={kind}");

        Assert.Contains(card.FindAll("label"), element => element.TextContent.Trim() == label);
    }

    // Review AC: tests for the review findings of the AC cards.

    /// <summary>
    /// A coil parallel to C resonates at f₀ only if X_L² − X_L·X_C + R² = 0 has a real root, so R ≤ X_C/2.
    /// With C = 80 nF and ω₀ = 10⁵ 1/s, X_C = 125 Ω, so 70 Ω is too much and the card names 62.5 Ω.
    /// A rated cos φ above 1 does not exist.
    /// </summary>
    [Theory]
    [InlineData("resonance", "circuit=CoilParallelCapacitor&find=Inductance&resonanceFrequency=15915.494309189535&resonanceFrequencyUnit=Hz&resistance=70&capacitance=80", "No coil resonates at f₀ with this C and R. The coil resistance must be at most 1/(2·ω₀·C) = 62.5 Ω.")]
    [InlineData("unbalanced", "loadGivenAs=Power&powerFactor1=1.2", "The cos φ of Z₁ must be greater than 0 and at most 1.")]
    [InlineData("unbalanced", "loadGivenAs=Power&power1=0", "The power of Z₁ must be greater than zero. Leave it empty for an open phase.")]
    public void AnImpossibleResonanceOrRatedLoadIsAnError(string cardId, string inputs, string message)
    {
        IRenderedComponent<DynamicComponent> card = RenderCard(cardId);

        LoadInputs(card, inputs);

        Assert.Equal(message, card.Find(".message.error").TextContent.Trim());
    }

    /// <summary>
    /// A capacitive load has a negative Q. 1 kW at cos φ = 0.8 capacitive takes Q = −1 kW · 0.6/0.8 = −750 var.
    /// With an ideal neutral the other load is resistive, so Q total = −750 var.
    /// </summary>
    [Fact]
    public void ACapacitiveRatedLoadTakesNegativeReactivePower()
    {
        IRenderedComponent<DynamicComponent> card = RenderCard("unbalanced");

        LoadInputs(card, "connection=StarWithNeutral&loadGivenAs=Power&capacitive2=1");

        (string value, string unit) = FindRow(card, "Q total");
        Assert.Equal("var", unit);
        Assert.Equal(-750, double.Parse(value.Replace('−', '-'), CultureInfo.InvariantCulture), 1e-3);
    }

    /// <summary>
    /// The filter with a load R_L = 1 kΩ and R = 1 kΩ, so R ∥ R_L = 500 Ω.
    /// RC low-pass with 100 nF: f_c = 1/(2π · 500 Ω · 100 nF) = 3.18310 kHz and K = 0.5 = −6.0206 dB.
    /// At 10 kHz |H| = 0.5/√(1 + (10/3.18310)²) = 0.5/3.29691 = 0.151657.
    /// RC high-pass: C is the series part, so K = 1 and |H| = 1/√(1 + (3.18310/10)²) = 0.952898.
    /// RL high-pass with 10 mH: f_c = 500 Ω/(2π · 10 mH) = 7.95775 kHz, K = 0.5 and |H| = 0.5/√(1 + 0.795775²) = 0.391239.
    /// </summary>
    [Theory]
    [InlineData("loadResistance=1", "f_c", 3.18310, "kHz")]
    [InlineData("loadResistance=1", "R ∥ R_L", 500, "Ω")]
    [InlineData("loadResistance=1", "Passband gain", -6.0206, "dB")]
    [InlineData("loadResistance=1", "|H|", 0.151657, "")]
    [InlineData("loadResistance=1&type=HighPass", "|H|", 0.952898, "")]
    [InlineData("loadResistance=1&type=HighPass&parts=RL", "f_c", 7.95775, "kHz")]
    [InlineData("loadResistance=1&type=HighPass&parts=RL", "|H|", 0.391239, "")]
    public void TheFilterLoadSetsTheCornerAndThePassbandGain(string inputs, string label, double expected, string unit)
    {
        IRenderedComponent<DynamicComponent> card = RenderCard("filter-bode");

        LoadInputs(card, inputs);

        (string value, string shownUnit) = FindRow(card, label);
        double shown = double.Parse(value.Replace('−', '-'), CultureInfo.InvariantCulture);

        Assert.Equal(unit, shownUnit);
        Assert.True(Math.Abs(shown - expected) <= Tolerance * Math.Abs(expected), $"{label}: {value} {shownUnit}, expected {expected}");
    }

    /// <summary>
    /// 1/(2π) Hz gives exactly ω = 1 1/s. A coil of 1 H without R parallel to 1 F has j1 Ω ∥ −j1 Ω, which is an open circuit.
    /// Before, the core divided by zero and the card showed the general range message.
    /// </summary>
    [Fact]
    public void TheCoilCircuitAtExactResonanceShowsTheResonanceMessage()
    {
        IRenderedComponent<DynamicComponent> card = RenderCard("impedance");

        LoadInputs(card, "circuit=CoilParallelCapacitor&frequency=0.15915494309189535&frequencyUnit=Hz"
            + "&resistance=&inductance=1&inductanceUnit=H&capacitance=1&capacitanceUnit=F");

        Assert.Contains("exactly at parallel resonance", card.Find(".message.error").TextContent);
    }

    /// <summary>
    /// Two short circuits in parallel are a short circuit, so 0 ∥ 0 = 0 and not an infinite value.
    /// </summary>
    [Fact]
    public void TwoZerosInParallelGiveZero()
    {
        IRenderedComponent<DynamicComponent> card = RenderCard("phasor");

        LoadInputs(card, "operation=Parallel&firstNumberForm=Cartesian&firstNumber=0&firstNumberSecond=0"
            + "&secondNumberForm=Cartesian&secondNumber=0&secondNumberSecond=0");

        Assert.Empty(card.FindAll(".message.error"));
        Assert.Equal(0, double.Parse(FindRow(card, "|z|").Value, CultureInfo.InvariantCulture));
    }

    [Theory]
    [InlineData("system=ThreePhase", "Line-to-line voltage U (V)")]
    [InlineData("system=SinglePhase", "Voltage U (V)")]
    public void ThePowerCardNamesTheVoltageOfTheSystem(string inputs, string label)
    {
        IRenderedComponent<DynamicComponent> card = RenderCard("power");

        LoadInputs(card, inputs);

        Assert.Contains(card.FindAll("label"), element => element.TextContent.Trim().StartsWith(label, StringComparison.Ordinal));
    }

    // Review ThreePhase: tests for the review findings of the three-phase cards.

    /// <summary>
    /// The new options of the three-phase cards, worked by hand.
    /// 12.8 kW at cos φ = 0.8 on 400 V draw I = 12800 W / (√3 · 400 V · 0.8) = 23.094 A in star and in delta.
    /// A measured 10 A at cos φ = 0 is a pure reactance: Q = √3 · 400 V · 10 A = 6928.2 var.
    /// Z₁ = 9 Ω with Z_N = 1 Ω and L2, L3 open: I_N = 230.94 V / 10 Ω = 23.094 A, U_N'N = 23.094 V, P_N = 23.094² · 1 Ω.
    /// Transformer 630 kVA, 400 V, 6 %: c = 1.05 gives 1.05 · 15155.4 A = 15913.2 A. Behind 500 MVA with c = 1,
    /// |Z_Q + Z_k| = |2.65215 + j15.32951| mΩ, so I_k = 400 V / (√3 · 15.55725 mΩ) = 14844.5 A, and 296.89 A on the 20 kV side.
    /// S₂ = 472.5 kVA is β = 0.75, the default load, so η stays 98.9307 % and P₂ = 0.75 · 630 kVA · 0.9 = 425.25 kW.
    /// </summary>
    [Theory]
    [InlineData("three-phase", "loadGivenAs=Power&activePower=12.8&activePowerUnit=kW", "I line", 23.0940, "A")]
    [InlineData("three-phase", "loadGivenAs=Power&activePower=12.8&activePowerUnit=kW&connection=Delta", "I line", 23.0940, "A")]
    [InlineData("three-phase", "loadGivenAs=Measurement&lineCurrent=10&lineCurrentUnit=A&powerFactor=0", "Q", 6.92820, "kvar")]
    [InlineData("unbalanced", "connection=StarWithNeutral&impedance1Form=Cartesian&impedance1=9&impedance1Second=0&impedance2=&impedance2Second=&impedance3=&impedance3Second=&neutralImpedanceForm=Cartesian&neutralImpedance=1&neutralImpedanceSecond=0", "I_N", 23.0940, "A")]
    [InlineData("unbalanced", "connection=StarWithNeutral&impedance1Form=Cartesian&impedance1=9&impedance1Second=0&impedance2=&impedance2Second=&impedance3=&impedance3Second=&neutralImpedanceForm=Cartesian&neutralImpedance=1&neutralImpedanceSecond=0", "Star point shift", 23.0940, "V")]
    [InlineData("unbalanced", "connection=StarWithNeutral&impedance1Form=Cartesian&impedance1=9&impedance1Second=0&impedance2=&impedance2Second=&impedance3=&impedance3Second=&neutralImpedanceForm=Cartesian&neutralImpedance=1&neutralImpedanceSecond=0", "P_N in Z_N", 533.333, "W")]
    [InlineData("transformer", "voltageFactor=Plus5Percent", "I_k secondary", 15.9132, "kA")]
    [InlineData("transformer", "supplyShortCircuitPower=500&supplyShortCircuitPowerUnit=MVA", "I_k secondary", 14.8445, "kA")]
    [InlineData("transformer", "supplyShortCircuitPower=500&supplyShortCircuitPowerUnit=MVA", "I_k primary (fault on secondary)", 296.891, "A")]
    [InlineData("transformer", "loadGivenAs=ApparentPower&loadPower=472.5&loadPowerUnit=kVA", "β", 0.75, "")]
    [InlineData("transformer", "loadGivenAs=ApparentPower&loadPower=472.5&loadPowerUnit=kVA", "η", 98.9307, "%")]
    [InlineData("transformer", "loadGivenAs=Current&loadCurrent=681.995&loadCurrentUnit=A", "β", 0.75, "")]
    [InlineData("transformer", "", "P₂ (at U_2r)", 425.25, "kW")]
    public void TheThreePhaseOptionsShowTheirWorkedValues(string cardId, string inputs, string label, double expected, string unit)
    {
        IRenderedComponent<DynamicComponent> card = RenderCard(cardId);

        if (inputs.Length > 0)
        {
            LoadInputs(card, inputs);
        }

        (string value, string shownUnit) = FindRow(card, label);

        Assert.Equal(unit, shownUnit);
        double shown = double.Parse(value.Replace('−', '-'), CultureInfo.InvariantCulture);
        Assert.True(Math.Abs(shown - expected) <= Tolerance * Math.Abs(expected), $"{cardId} {label}: {value} {shownUnit}, expected {expected}");
    }

    /// <summary>
    /// A measured cos φ = 0 is a reactor or a capacitor bank. Its real part is exactly zero, so P is 0 W and not a few pW.
    /// </summary>
    [Fact]
    public void AMeasuredLoadWithCosPhiZeroTakesNoActivePower()
    {
        IRenderedComponent<DynamicComponent> card = RenderCard("three-phase");

        LoadInputs(card, "loadGivenAs=Measurement&lineCurrent=10&lineCurrentUnit=A&powerFactor=0");

        Assert.Equal(("0", "W"), FindRow(card, "P"));
    }

    [Fact]
    public void AnActiveNeutralImpedanceGivesAWarningAndAnIdealNeutral()
    {
        IRenderedComponent<DynamicComponent> card = RenderCard("unbalanced");

        LoadInputs(card, "connection=StarWithNeutral&neutralImpedanceForm=Cartesian&neutralImpedance=-1&neutralImpedanceSecond=0");

        Assert.Contains("ideal neutral", card.Find(".message").TextContent);
        Assert.Equal(23.0940, double.Parse(FindRow(card, "I_1").Value, CultureInfo.InvariantCulture), 1e-3);
    }

    [Fact]
    public void AnOverloadNamesTheLoadingGuides()
    {
        IRenderedComponent<DynamicComponent> card = RenderCard("transformer");

        LoadInputs(card, "loadFactor=1.2");

        Assert.Contains("IEC 60076-7", card.Find(".message").TextContent);
    }

    // Review Fields: tests for the review findings of the field cards.

    /// <summary>
    /// The default solenoid with its diameter: H = N·I / √(l² + D²) = 100 · 100 A / √(2 · (50 mm)²) = 141.421 kA/m
    /// and B = µ₀·H = 177.715 mT. A long solenoid would give N·I/l = 200 kA/m.
    /// </summary>
    [Fact]
    public void ASolenoidWithItsDiameterGivesTheExactCentreField()
    {
        IRenderedComponent<DynamicComponent> card = RenderCard("magnetic-field");

        LoadInputs(card, "arrangement=Solenoid&solenoidDiameter=50&solenoidDiameterUnit=mm");

        AssertFieldRow(141.421, "kA/m", FindRow(card, "H"));
        AssertFieldRow(177.715, "mT", FindRow(card, "B"));
    }

    /// <summary>
    /// The default toroid with a round cross-section between 20 mm and 40 mm: r_i = 10 mm and r_a = 20 mm.
    /// L₁ = µ₀·µr·(√r_a − √r_i)² / 2 = µ₀ · 2000 · 0.857864 mm = 2.15605 µH, so 50 turns give 5.39012 mH.
    /// The height is not needed, so an invalid height does not stop the card.
    /// </summary>
    [Fact]
    public void ARoundToroidNeedsNoHeight()
    {
        IRenderedComponent<DynamicComponent> card = RenderCard("inductor");

        LoadInputs(card, "shape=Toroid&toroidCrossSection=Round&toroidHeight=abc");

        AssertFieldRow(5.39012, "mH", FindRow(card, "L"));
    }

    /// <summary>
    /// The defaults B = 1.2 T, l = 0.5 m, I = 100 A and v = 10 m/s with α = 30°, so sin α = 0.5:
    /// F = B·I·l·sin α = 30 N and u = B·l·v·sin α = 3 V.
    /// </summary>
    [Theory]
    [InlineData("case=Force&angle=30", "F", 30, "N")]
    [InlineData("case=MovingConductor&angle=30", "u", 3, "V")]
    public void TheAngleScalesTheForceAndTheVoltageBySine(string inputs, string label, double expected, string unit)
    {
        IRenderedComponent<DynamicComponent> card = RenderCard("induction");

        LoadInputs(card, inputs);

        AssertFieldRow(expected, unit, FindRow(card, label));
    }

    [Fact]
    public void AnAngleAbove180DegreesIsAnError()
    {
        IRenderedComponent<DynamicComponent> card = RenderCard("induction");

        LoadInputs(card, "case=Force&angle=200");

        Assert.Contains("from 0° to 180°", card.Find(".message").TextContent);
    }

    /// <summary>
    /// Two layers show E₁ and E₂ but no E_max, which would repeat E₁. 1 kV over 1 mm of air and 2 mm of εr = 4:
    /// the effective gap is 1 mm + 2 mm / 4 = 1.5 mm, so E₁ = 0.666667 kV/mm and w max = ½·ε₀·E₁² = 1.96760 J/m³.
    /// </summary>
    [Fact]
    public void TwoLayersShowTheFieldOfEachLayerOnce()
    {
        IRenderedComponent<DynamicComponent> card = RenderCard("capacitor");

        LoadInputs(card, "shape=TwoLayerPlate");

        AssertFieldRow(0.666667, "kV/mm", FindRow(card, "E₁"));
        AssertFieldRow(1.96760, "J/m³", FindRow(card, "w max"));
        Assert.DoesNotContain(card.FindAll(".result-group td.label"), cell => cell.TextContent.Trim() == ShownText("E_max"));
    }

    private static void AssertFieldRow(double expected, string unit, (string Value, string Unit) shown)
    {
        Assert.Equal(unit, shown.Unit);
        Assert.Equal(expected, double.Parse(shown.Value.Replace('−', '-'), CultureInfo.InvariantCulture), Math.Abs(expected) * Tolerance);
    }

    // Review Practice: tests for the review findings of the practice cards.

    [Theory]
    // Out and back: R = 2·l / (κ·A) · (1 + α₂₀·Δθ) = 200 m / (58 S·m/mm² · 2.5 mm²) · 1.1965 = 1.65034 Ω.
    [InlineData("conductor-resistance", "outAndBack=1&conductorTemperature=70", "R at θ", 1.65034, "Ω")]
    // Aluminium at 70 °C: ρ = 0.028264 · 1.2015 = 0.0339592 Ω·mm²/m. ΔU = √3 · 32 A · 50 m · (ρ/6 mm² · 0.9 + 0.08 mΩ/m · 0.43589)
    // = 14.2132 V, which is 3.55330 % of 400 V.
    [InlineData("voltage-drop", "material=Aluminium", "Δu", 3.55330, "%")]
    // DC: ΔU = 2 · 5 A · 10 m · 0.0206293 Ω·mm²/m / 2.5 mm² = 0.825172 V, which is 3.43822 % of 24 V.
    [InlineData("voltage-drop", "system=DirectCurrent&nominalVoltage=24&current=5&length=10&crossSection=2.5", "Δu", 3.43822, "%")]
    // Single-phase at cos φ = 1: ΔU = 2 · 16 A · 20 m · 0.0206293 / 1.5 mm² = 8.80184 V, which is 3.82689 % of 230 V.
    [InlineData("voltage-drop", "system=SinglePhase&nominalVoltage=230&current=16&length=20&crossSection=1.5&powerFactor=1", "Δu", 3.82689, "%")]
    // Annex G: ρ = 0.0225 Ω·mm²/m. ΔU = √3 · 32 A · 50 m · (0.0225/6 · 0.9 + 0.00008 · 0.43589) Ω/m = 9.44971 V, 2.36243 %.
    [InlineData("voltage-drop", "annexGResistivity=1", "Δu", 2.36243, "%")]
    [InlineData("voltage-drop", "annexGResistivity=1", "ρ", 0.0225, "Ω·mm²/m")]
    // C16 needs 160 A: l max = (218.5 V / 160 A − 0.3 Ω) / 0.0284092 Ω/m = 37.5099 m.
    // D16 needs 320 A: l max = (218.5 V / 320 A − 0.3 Ω) / 0.0284092 Ω/m = 13.4750 m.
    [InlineData("fault-loop", "curve=C", "l max", 37.5099, "m")]
    [InlineData("fault-loop", "curve=D", "l max", 13.4750, "m")]
    // Center tap: one diode in the path, Û = √2 · 12 V − 0.7 V = 16.2706 V, U_R = 2·√2 · 12 V = 33.9411 V.
    [InlineData("rectifier", "circuit=CenterTap", "Û", 16.2706, "V")]
    [InlineData("rectifier", "circuit=CenterTap", "U_R max", 33.9411, "V")]
    // Half-wave: f_r = 50 Hz, ΔU = 1 A / (50 Hz · 4700 µF) = 4.25532 V.
    [InlineData("rectifier", "circuit=HalfWave", "ΔU (pp)", 4.25532, "V")]
    // Single-phase motor: I_N = 2.2 kW / (0.8 · 230 V · 0.9) = 13.2850 A.
    [InlineData("motor", "system=SinglePhase&ratedOutput=2.2&voltage=230&efficiency=80&powerFactor=0.9", "I_N", 13.2850, "A")]
    // Current load: the pack current is the entered 2 A, C-rate = 2 A / 6 Ah = 0.333333 C.
    [InlineData("battery", "byPower=0&loadCurrent=2", "C-rate", 0.333333, "C")]
    // Six lead-acid cells of 2 V give 12 V. A custom cell of 3.7 V in 4s gives 14.8 V.
    [InlineData("battery", "chemistry=LeadAcid&cellsInSeries=6&cellsInParallel=1&cellCapacity=7", "U", 12, "V")]
    [InlineData("battery", "chemistry=Custom&cellVoltage=3.7", "U", 14.8, "V")]
    // Without a heat sink: T_j = 25 °C + 1 W · 62 K/W = 87 °C, P_max = (150 − 25) K / 62 K/W = 2.01613 W.
    [InlineData("thermal", "heatSink=0&junctionToAmbient=62&powerLoss=1&ambientTemperature=25", "T_j", 87, "°C")]
    [InlineData("thermal", "heatSink=0&junctionToAmbient=62&powerLoss=1&ambientTemperature=25", "P_max at T_jmax", 2.01613, "W")]
    // Six bands: the red TCR band stands for 50 ppm/K (IEC 60062).
    [InlineData("color-code", "thirdDigit=Black&tolerance=Brown&temperatureCoefficient=Red", "TCR", 50, "ppm/K")]
    public void ThePracticeOptionsShowTheirValues(string cardId, string inputs, string label, double expected, string unit)
    {
        IRenderedComponent<DynamicComponent> card = RenderCard(cardId);

        LoadInputs(card, inputs);

        (string value, string shownUnit) = FindRow(card, label);
        Assert.Equal(unit, shownUnit);
        double shown = double.Parse(value.Replace('−', '-'), CultureInfo.InvariantCulture);
        Assert.True(Math.Abs(shown - expected) <= Tolerance * Math.Abs(expected), $"{cardId} {label}: {value} {shownUnit}, expected {expected}");
    }

    /// <summary>
    /// D16 needs 320 A, but 30 m of 1.5 mm² behind 0.3 Ω give only I_k1 = 189.6 A. C16 needs 160 A and is met.
    /// </summary>
    [Theory]
    [InlineData("curve=C", "met")]
    [InlineData("curve=D", "not met")]
    public void EachCurveGivesItsVerdict(string inputs, string verdict)
    {
        IRenderedComponent<DynamicComponent> card = RenderCard("fault-loop");

        LoadInputs(card, inputs);

        Assert.Equal(verdict, FindRow(card, "Disconnection (I_k1 ≥ I_a)").Value);
    }

    /// <summary>
    /// Annex G fixes ρ, so the conductor temperature is not used. Even a temperature outside the linear model gives no warning.
    /// </summary>
    [Fact]
    public void TheAnnexGResistivityIgnoresTheTemperature()
    {
        IRenderedComponent<DynamicComponent> card = RenderCard("voltage-drop");

        LoadInputs(card, "annexGResistivity=1&conductorTemperature=500");

        Assert.Empty(card.FindAll(".message.error"));
        Assert.DoesNotContain(card.FindAll(".message"), message => message.TextContent.Contains("linear model"));
        Assert.Contains(card.FindAll("input"), input => input.HasAttribute("disabled") && input.GetAttribute("value") == "500");
    }

    /// <summary>
    /// Without a heat sink the case and the sink have no own temperature, so their rows and R_thSA at most are left out.
    /// </summary>
    [Fact]
    public void WithoutAHeatSinkTheCaseAndSinkRowsAreLeftOut()
    {
        IRenderedComponent<DynamicComponent> card = RenderCard("thermal");

        LoadInputs(card, "heatSink=0");

        string[] labels = card.FindAll(".result-group td.label").Select(cell => cell.TextContent.Trim()).ToArray();
        Assert.Contains(ShownText("T_j"), labels);
        Assert.DoesNotContain(ShownText("T_case"), labels);
        Assert.DoesNotContain(ShownText("T_sink"), labels);
        Assert.DoesNotContain(ShownText("R_thSA at most"), labels);
    }

    /// <summary>
    /// A chemistry fixes the cell voltage, so its field is disabled and shows 2 for lead-acid.
    /// </summary>
    [Fact]
    public void AChemistryFixesTheCellVoltage()
    {
        IRenderedComponent<DynamicComponent> card = RenderCard("battery");

        LoadInputs(card, "chemistry=LeadAcid&cellVoltage=5");

        Assert.Contains(card.FindAll("input"), input => input.HasAttribute("disabled") && input.GetAttribute("value") == "2");
    }

    /// <summary>
    /// The voltage of a three-phase motor is the line-to-line voltage. Single-phase has only one voltage.
    /// </summary>
    [Theory]
    [InlineData("system=ThreePhase", "Line-to-line voltage U")]
    [InlineData("system=SinglePhase", "Voltage U")]
    public void TheMotorVoltageLabelFollowsTheSystem(string inputs, string label)
    {
        IRenderedComponent<DynamicComponent> card = RenderCard("motor");

        LoadInputs(card, inputs);

        Assert.Contains(card.FindAll("label"), element => element.TextContent.Trim().StartsWith(label + " ", StringComparison.Ordinal)
            || element.TextContent.Trim() == label);
    }

    /// <summary>
    /// 4.8 kΩ shows as yellow, grey, red. 4.8 is in none of E6, E12, E24 and E96.
    /// </summary>
    [Fact]
    public void AValueOutsideTheCheckedSeriesSaysSo()
    {
        IRenderedComponent<DynamicComponent> card = RenderCard("color-code");

        LoadInputs(card, "fromColors=0&resistance=4.8");

        Assert.Equal("not in E6–E96", FindRow(card, "E series").Value);
    }

    // Review Transients: tests for the review findings of the transient cards.

    /// <summary>
    /// 1.2 A in 100 mH discharge through 10 Ω with U = 0. R takes the whole stored energy ½·L·i_L(0)² =
    /// ½ · 0.1 H · (1.2 A)² = 72 mJ.
    /// </summary>
    [Fact]
    public void ACoilDischargeShowsItsHeat()
    {
        IRenderedComponent<DynamicComponent> card = RenderCard("rc-rl");

        LoadInputs(card, "circuit=Rl&voltage=0&startCurrent=1.2&resistance=10&resistanceUnit=Ω&inductance=100&inductanceUnit=mH");

        Assert.Equal(("72", "mJ"), FindRow(card, "Heat in R (whole transient)"));
    }

    /// <summary>
    /// u_C approaches U = 12 V but never reaches it, so a target of 12 V has no time.
    /// </summary>
    [Fact]
    public void ATargetAtTheFinalValueSaysItIsOnlyApproached()
    {
        IRenderedComponent<DynamicComponent> card = RenderCard("rc-rl");

        LoadInputs(card, "targetVoltage=12");

        Assert.DoesNotContain(card.FindAll(".result-group td.label"), cell => cell.TextContent.Trim() == "Time to target");
        Assert.Contains("only approached", card.Find(".message").TextContent);
    }

    /// <summary>
    /// Exact 2 % settling time. Ogata, Modern Control Engineering, example 5-1: ζ = 0.6 and ω_n = 5 rad/s, here
    /// L = 1 H, C = 0.04 F and R = 6 Ω. Worked by hand: M_p = 9.48 % and M_p² = 0.90 %, so u_C falls back through 102 %
    /// after the first peak, at 1.18860 s. The envelope estimate gave 1.37839 s.
    /// </summary>
    [Fact]
    public void TheSettlingTimeIsExactAboveTwoPercentOvershoot()
    {
        IRenderedComponent<DynamicComponent> card = RenderCard("rlc-step");

        LoadInputs(card, "resistance=6&resistanceUnit=Ω&inductance=1&inductanceUnit=H&capacitance=0.04&capacitanceUnit=F");

        (string settling, string settlingUnit) = FindRow(card, "Settling ±2 %");
        Assert.Equal("s", settlingUnit);
        Assert.Equal(1.18860, double.Parse(settling, CultureInfo.InvariantCulture), 1e-4);
    }

    /// <summary>
    /// A capacitor charged to 10 V discharges through 20 Ω and 10 mH with U = 0, so the step is −10 V and ζ = 0.1.
    /// Worked by hand: u_C swings to 0 V − 10 V · 0.729248 = −7.29248 V. ω_d = 10⁴ · √0.99 rad/s and α = 1000 1/s,
    /// so i peaks at t = atan2(ω_d, α)/ω_d = 147.804 µs with −10 V/(ω_d·L) · e^(−αt) · sin ω_d t = −86.2600 mA.
    /// </summary>
    [Fact]
    public void AChargedCapacitorDischargesThroughTheCoil()
    {
        IRenderedComponent<DynamicComponent> card = RenderCard("rlc-step");

        LoadInputs(card, "voltage=0&startVoltage=10");

        (string peak, string peakUnit) = FindRow(card, "u_C peak");
        Assert.Equal("V", peakUnit);
        Assert.Equal(-7.29248, double.Parse(peak.Replace('−', '-'), CultureInfo.InvariantCulture), 1e-4);

        (string current, string currentUnit) = FindRow(card, "i peak");
        Assert.Equal("mA", currentUnit);
        Assert.Equal(-86.2600, double.Parse(current.Replace('−', '-'), CultureInfo.InvariantCulture), 1e-3);
        Assert.Equal(("72.9248", "%"), FindRow(card, "Overshoot"));
    }

    /// <summary>
    /// U = 5 V and u_C(0) = 5 V leave no step, so the card shows no response.
    /// </summary>
    [Fact]
    public void AStartVoltageEqualToUShowsNoResponse()
    {
        IRenderedComponent<DynamicComponent> card = RenderCard("rlc-step");

        LoadInputs(card, "voltage=5&startVoltage=5");

        Assert.DoesNotContain(card.FindAll(".result-group td.label"), cell => cell.TextContent.Trim() == "Overshoot");
        Assert.Contains("U equals the start voltage", card.Find(".message").TextContent);
    }

    /// <summary>
    /// With R = 0 the overshoot is 100 % for ever, so there is no settling time.
    /// </summary>
    [Fact]
    public void WithoutResistanceTheCardSaysItNeverSettles()
    {
        IRenderedComponent<DynamicComponent> card = RenderCard("rlc-step");

        LoadInputs(card, "resistance=0");

        Assert.Equal(("100", "%"), FindRow(card, "Overshoot"));
        Assert.Contains("never decays", card.Find(".message").TextContent);
    }

    /// <summary>
    /// The default card has ζ = 0.1 and ω₀ = 10⁴ rad/s. Worked by hand: M_p = 72.92 %, and M_pᵏ &gt; 2 % up to k = 12.
    /// After the 12th extremum at 12π/ω_d = 3.7889 ms, u_C enters the band at 38.3833/ω₀ = 3.83833 ms.
    /// </summary>
    [Fact]
    public void TheDefaultSettlingTimeIsExact()
    {
        IRenderedComponent<DynamicComponent> card = RenderCard("rlc-step");

        Assert.Equal(("3.83833", "ms"), FindRow(card, "Settling ±2 %"));
    }

    // Review Signals: tests for the review findings of the signal cards.

    /// <summary>
    /// D = U·I₁·√(THD_F² + (I₀/I₁)²) = 230 V · 1e-170 A · √0.1205 = 7.98402e-169 var with the default rows of 30, 15, 8
    /// and 4 %. The form U·√(ΣI_n² + I₀²) squared the currents to about 1e-341, which underflows, and showed 0 var.
    /// </summary>
    [Fact]
    public void TheDistortionPowerOfTinyCurrentsDoesNotUnderflow()
    {
        IRenderedComponent<DynamicComponent> card = RenderCard("harmonics");

        LoadInputs(card, "fundamental=1e-170&currentUnit=A");

        (string value, string unit) = FindRow(card, "D");
        Assert.Equal("pvar", unit);
        Assert.Equal(7.98402e-157, double.Parse(value.Replace('−', '-'), CultureInfo.InvariantCulture), 7.98402e-157 * Tolerance);
    }

    /// <summary>
    /// The fundamental of the default current has I₁ = 10 A and cos φ₁ = 0.98 on 230 V.
    /// Q₁ = U·I₁·sin φ₁ = 230 V · 10 A · √(1 − 0.98²) = 457.694 var, negative for a capacitive fundamental.
    /// </summary>
    [Theory]
    [InlineData("0", "457.694")]
    [InlineData("1", "−457.694")]
    public void TheReactivePowerOfTheFundamentalIsSigned(string capacitive, string expected)
    {
        IRenderedComponent<DynamicComponent> card = RenderCard("harmonics");

        LoadInputs(card, $"capacitive={capacitive}");

        Assert.Equal((expected, "var"), FindRow(card, "Q₁"));
    }

    /// <summary>
    /// TDD of IEEE 519: √ΣI_n² / I_L = 3.47131 A / 20 A = 17.3566 % for the default harmonics of 3, 1.5, 0.8 and 0.4 A.
    /// </summary>
    [Fact]
    public void TheDemandCurrentGivesTheTdd()
    {
        IRenderedComponent<DynamicComponent> card = RenderCard("harmonics");

        LoadInputs(card, "demandCurrent=20");

        Assert.Equal(17.3566, double.Parse(FindRow(card, "TDD").Value, CultureInfo.InvariantCulture), 17.3566 * Tolerance);
    }

    /// <summary>
    /// IEC 61000-2-2 sums the THD up to the order 40 and IEEE 519 up to 50. An order of 61 still counts, with a warning.
    /// </summary>
    [Fact]
    public void AnOrderAbove50GivesAWarning()
    {
        IRenderedComponent<DynamicComponent> card = RenderCard("harmonics");

        LoadInputs(card, "order1=61");

        Assert.Contains("Orders above 50", card.Find(".message.warning").TextContent);
        Assert.Equal(34.7131, double.Parse(FindRow(card, "THD_F").Value, CultureInfo.InvariantCulture), 1e-3);
    }

    /// <summary>
    /// The square wave has U_n/U₁ = 1/n for odd n. Worked by hand: √(1/3² + 1/5² + … + 1/39²) = 47.0322 % up to H = 40
    /// and √(1/3² + … + 1/49²) = 47.2971 % up to H = 50. All orders give √(π²/8 − 1) = 48.3426 %.
    /// </summary>
    [Theory]
    [InlineData("All", 48.3426)]
    [InlineData("40", 47.0322)]
    [InlineData("50", 47.2971)]
    public void TheFourierThdStopsAtTheChosenOrder(string limit, double expected)
    {
        IRenderedComponent<DynamicComponent> card = RenderCard("fourier");

        LoadInputs(card, $"distortionLimit={limit}");

        Assert.Equal(expected, double.Parse(FindRow(card, "THD").Value, CultureInfo.InvariantCulture), expected * Tolerance);
    }

    [Fact]
    public void TheFourierCardShowsTheRmsValueOfTheWaveform()
    {
        IRenderedComponent<DynamicComponent> card = RenderCard("fourier");

        // A square wave with Û = 10 V has U = Û = 10 V.
        Assert.Equal(("10", "V"), FindRow(card, "U (RMS)"));
    }

    /// <summary>
    /// Half-wave rectified sine with Û = 325 V and ū = Û/π. DC coupled: 1.1107 · 325 V/π = 114.905 V against U = 162.5 V,
    /// an error of −29.2893 %. AC coupled, worked by hand: 1/T·∫|u − ū| dt = (2·cos θ₀ − (π − 2θ₀)/π)/π = 0.350842·Û
    /// with θ₀ = arcsin(1/π) = 0.323946, so the meter reads 1.1107 · 0.350842 · 325 V = 126.649 V. The true-RMS meter
    /// reads U~ = Û·√(1/4 − 1/π²) = 125.316 V, so the error is +1.06305 %.
    /// </summary>
    [Theory]
    [InlineData("0", "DC coupled", 114.905, 162.5, -29.2893)]
    [InlineData("1", "AC coupled", 126.649, 125.316, 1.06305)]
    public void TheMeterReadingFollowsTheCoupling(string acCoupled, string coupling, double average, double trueRms, double errorPercent)
    {
        IRenderedComponent<DynamicComponent> card = RenderCard("rms");

        LoadInputs(card, $"acCoupled={acCoupled}");

        Assert.Equal(average, double.Parse(FindRow(card, $"Average-responding, {coupling}").Value, CultureInfo.InvariantCulture), average * Tolerance);
        Assert.Equal(trueRms, double.Parse(FindRow(card, $"True RMS, {coupling}").Value, CultureInfo.InvariantCulture), trueRms * Tolerance);
        double error = double.Parse(FindRow(card, "Average-responding error").Value.Replace('−', '-'), CultureInfo.InvariantCulture);
        Assert.Equal(errorPercent, error, Math.Abs(errorPercent) * Tolerance);
    }

    /// <summary>
    /// A pulse with D = 100 % is pure DC. Behind the coupling capacitor both meters read 0, so there is no error to show.
    /// </summary>
    [Fact]
    public void ADirectVoltageHasNoAcMeterError()
    {
        IRenderedComponent<DynamicComponent> card = RenderCard("rms");

        LoadInputs(card, "shape=Pulse&duty=100&acCoupled=1");

        Assert.Equal("no AC part", FindRow(card, "Average-responding error").Value);
    }

    private IRenderedComponent<DynamicComponent> RenderCard(string cardId)
    {
        CardEntry entry = CardCatalog.All.Single(card => card.Id == cardId);
        return Render<DynamicComponent>(parameters => parameters.Add(component => component.Type, entry.ComponentType));
    }

    /// <summary>
    /// The card calls StateHasChanged, so the inputs are set on the dispatcher of the renderer, like in the app.
    /// </summary>
    private static void LoadInputs(IRenderedComponent<DynamicComponent> card, string inputs)
    {
        card.InvokeAsync(() => ((IShareableCard)card.Instance.Instance!).LoadInputs(ShareValues.Parse(inputs))).GetAwaiter().GetResult();
    }

    /// <summary>
    /// Finds a row by its label as the code writes it, for example "I_k".
    /// </summary>
    /// <remarks>
    /// The table lowers the index in a sub element, so the text of the cell is "Ik" without the "_".
    /// The helper compares in that form. A test that reads TextContent itself must leave out the "_" too.
    /// </remarks>
    private static (string Value, string Unit) FindRow(IRenderedComponent<DynamicComponent> card, string label)
    {
        string shownLabel = ShownText(label);
        var row = card.FindAll(".result-group tr")
            .FirstOrDefault(row => row.QuerySelector(".label")?.TextContent.Trim() == shownLabel);

        Assert.True(row is not null, $"No result row \"{label}\". Message: {card.FindAll(".message").FirstOrDefault()?.TextContent}");

        return (row.QuerySelector(".value")!.TextContent.Trim(), row.QuerySelector(".unit")!.TextContent.Trim());
    }

    /// <summary>
    /// The text of a label on the page: "I_k" becomes "Ik", because the index is in its own sub element.
    /// </summary>
    private static string ShownText(string label) => string.Concat(Subscript.Split(label).Select(part => part.Text));
}

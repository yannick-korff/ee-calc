using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;

namespace EeCalc.Web.Tests;

/// <summary>
/// Renders every card of the catalog, so a new card is tested without writing a new test.
/// </summary>
public class CardTests : BunitContext
{
    public CardTests()
    {
        // The cards only call the clipboard, which needs no answer in a test.
        JSInterop.Mode = JSRuntimeMode.Loose;
        Services.AddSingleton<CardNavigator>();
    }

    public static TheoryData<string> CardIds()
    {
        var ids = new TheoryData<string>();

        foreach (CardEntry entry in CardCatalog.All)
        {
            ids.Add(entry.Id);
        }

        return ids;
    }

    /// <summary>
    /// Values that a hand-edited link could contain. None of them may break a card.
    /// </summary>
    private static readonly string[] HostileValues =
    [
        "", "abc", "-1", "0", "1e308", "1e-320", "1e400", "NaN", "Infinity", "∞", "dBµV", "ThreePhase", "999",
    ];

    [Theory]
    [MemberData(nameof(CardIds))]
    public void ACardHasNoHeadingOfItsOwn(string cardId)
    {
        // The page draws the heading from the catalog, so a second one in the card would show twice.
        CardEntry entry = CardCatalog.All.Single(card => card.Id == cardId);

        IRenderedComponent<DynamicComponent> card = RenderCard(entry);

        Assert.Empty(card.FindAll("h2"));
    }

    [Theory]
    [MemberData(nameof(CardIds))]
    public void EveryCardCanBeShared(string cardId)
    {
        CardEntry entry = CardCatalog.All.Single(card => card.Id == cardId);

        Assert.True(entry.ComponentType.IsAssignableTo(typeof(IShareableCard)), $"{cardId} has no share link.");
    }

    /// <summary>
    /// Every number in the link is doubled and loaded into a new card. Saving that card must give
    /// exactly the changed values back. This finds an input that is saved under one name and loaded
    /// under another, or not loaded at all.
    /// </summary>
    [Theory]
    [MemberData(nameof(CardIds))]
    public void ChangedInputsComeBackFromTheLink(string cardId)
    {
        CardEntry entry = CardCatalog.All.Single(card => card.Id == cardId);
        Dictionary<string, string> saved = ReadPairs(SaveInputs(RenderCard(entry)));

        var changed = new ShareValues();

        foreach ((string name, string value) in saved)
        {
            // "0" and "1" can be switches (ShareValues.FromBool), which have no doubled value.
            changed[name] = value is not ("0" or "1") && double.TryParse(value, System.Globalization.CultureInfo.InvariantCulture, out double number)
                ? (number * 2).ToString(System.Globalization.CultureInfo.InvariantCulture)
                : value;
        }

        IRenderedComponent<DynamicComponent> secondCard = RenderCard(entry);
        LoadInputs(secondCard, changed);

        Assert.Equal(ReadPairs(changed.ToText()), ReadPairs(SaveInputs(secondCard)));
    }

    /// <summary>
    /// Each input of a card gets each hostile value, one after the other. The card must neither throw
    /// nor fail to render. It may only show an error message.
    /// </summary>
    [Theory]
    [MemberData(nameof(CardIds))]
    public void HostileValuesInALinkDoNotBreakTheCard(string cardId)
    {
        CardEntry entry = CardCatalog.All.Single(card => card.Id == cardId);
        IEnumerable<string> names = ReadPairs(SaveInputs(RenderCard(entry))).Keys;

        foreach (string name in names)
        {
            foreach (string hostileValue in HostileValues)
            {
                IRenderedComponent<DynamicComponent> card = RenderCard(entry);

                Exception? exception = Record.Exception(() => LoadInputs(card, new ShareValues { [name] = hostileValue }));

                Assert.True(exception is null, $"{cardId}: {name}={hostileValue} throws {exception?.GetType().Name}: {exception?.Message}");
                AssertNoBrokenNumber(card, $"{cardId}: {name}={hostileValue}");
            }
        }
    }

    [Theory]
    [InlineData("unbalanced", "connection=StarWithoutNeutral&impedance1Form=Cartesian&impedance1=0&impedance1Second=10&impedance2Form=Cartesian&impedance2=0&impedance2Second=-10&impedance3=&impedance3Second=")]
    [InlineData("unbalanced", "impedance1=&impedance1Second=&impedance2=&impedance2Second=&impedance3=&impedance3Second=")]
    [InlineData("transformer", "loadFactor=1e300")]
    [InlineData("transformer", "shortCircuitImpedance=1&loadLoss=1e300")]
    [InlineData("fourier", "shape=PhaseControlledSine&firingAngle=179.9999&highestOrder=99")]
    [InlineData("rms", "shape=Pulse&duty=1e-300")]
    [InlineData("rlc-step", "resistance=0&inductance=1e-300&inductanceUnit=H")]
    [InlineData("rc-rl", "time=1e300&timeUnit=s&targetVoltage=11.999999999")]
    [InlineData("harmonics", "order1=3&harmonicCurrent1=1e300&percent=0")]
    [InlineData("resonance", "resistance=1e10")]
    [InlineData("resonance", "find=Capacitance&resonanceFrequency=1e-300&resonanceFrequencyUnit=Hz&inductance=1e-300&inductanceUnit=H")]
    [InlineData("resonance", "find=Inductance&resonanceFrequency=1e300&capacitance=1e300&capacitanceUnit=pF")]
    [InlineData("resonance", "circuit=CoilParallelCapacitor&find=Capacitance&resonanceFrequency=1e-300&resistance=1e300")]
    [InlineData("unbalanced", "loadGivenAs=Power&power1=1e-300&powerFactor1=1e-300&powerUnit=W")]
    [InlineData("unbalanced", "loadGivenAs=Power&power1=1e300&power2=1e300&power3=1e300")]
    [InlineData("resonance", "resistance=0")]
    [InlineData("resonance", "circuit=CoilParallelCapacitor&resistance=90")]
    [InlineData("impedance", "circuit=CoilParallelCapacitor&resistance=&inductance=")]
    [InlineData("phasor", "firstNumber=1.5e308&firstNumberSecond=1.5e308")]
    [InlineData("filter-bode", "frequency=1e300")]
    [InlineData("led-resistor", "supplyVoltage=2.0000000000000004&forwardVoltage=2&ledsPerString=1&forwardCurrent=1e307&forwardCurrentUnit=A")]
    [InlineData("capacitor", "shape=Coaxial&innerDiameter=2e-300&outerDiameter=2.5e-300")]
    [InlineData("series-parallel", "parallel=1&part1=1e-300&partUnit=Ω")]
    [InlineData("three-phase", "lineVoltage=1e300")]
    [InlineData("wire-gauge", "fromAwg=0&crossSection=1e-300")]
    [InlineData("wire-gauge", "fromAwg=0&crossSection=1e300")]
    [InlineData("fault-loop", "length=1e300")]
    [InlineData("fault-loop", "supplyLoopImpedance=1e300&ratedCurrent=1e-300")]
    [InlineData("motor", "speed=1e300&frequency=1e-300")]
    [InlineData("motor", "ratedOutput=1e300&voltage=1e-300&powerFactor=1e-300")]
    [InlineData("rectifier", "loadCurrent=0&ripple=1")]
    [InlineData("rectifier", "frequency=1e300&capacitance=1e300")]
    [InlineData("battery", "cellCapacity=1e300&cellsInSeries=1000&cellsInParallel=1000&loadPower=1e-300")]
    [InlineData("battery", "byPower=0&loadCurrent=1e300&chargeCurrent=1e-300")]
    [InlineData("color-code", "fromColors=0&resistance=1e300")]
    [InlineData("color-code", "fromColors=0&resistance=0.0999&resistanceUnit=Ω")]
    [InlineData("color-code", "firstDigit=White&secondDigit=White&thirdDigit=White&multiplier=White&tolerance=Silver&temperatureCoefficient=Grey")]
    [InlineData("color-code", "firstDigit=Black&secondDigit=Black")]
    [InlineData("battery", "cellCapacity=1e300&chargeCurrent=1e-300")]
    [InlineData("rectifier", "loadCurrent=1e-300&loadCurrentUnit=A&ripple=1e308")]
    [InlineData("motor", "speed=1500&frequency=")]
    public void ExtremeLinksDoNotBreakTheCard(string cardId, string inputs)
    {
        CardEntry entry = CardCatalog.All.Single(card => card.Id == cardId);
        IRenderedComponent<DynamicComponent> card = RenderCard(entry);

        LoadInputs(card, ShareValues.Parse(inputs));

        AssertNoBrokenNumber(card, $"{cardId}: {inputs}");
    }

    /// <summary>
    /// Every option of every select can be chosen and chosen back, as in the browser. The select gets the value of the
    /// option and afterwards shows it. An option without a value (Blazor drops value="@false") fails here.
    /// </summary>
    [Theory]
    [MemberData(nameof(CardIds))]
    public void EverySelectCanBeSwitchedBackAndForth(string cardId)
    {
        CardEntry entry = CardCatalog.All.Single(card => card.Id == cardId);
        IRenderedComponent<DynamicComponent> card = RenderCard(entry);

        for (int index = 0; index < card.FindAll("select").Count; index++)
        {
            var options = card.FindAll("select")[index].QuerySelectorAll("option").ToList();
            string first = options[0].GetAttribute("value") ?? "";

            foreach (var option in options)
            {
                Assert.True(option.HasAttribute("value"), $"{cardId}: an option \"{option.TextContent.Trim()}\" has no value.");
            }

            foreach (string value in options.Skip(1).Select(option => option.GetAttribute("value")!).Append(first))
            {
                card.FindAll("select")[index].Change(value);
                Assert.Equal(value, card.FindAll("select")[index].GetAttribute("value"));
            }
        }
    }

    // ---------- Helpers ----------

    /// <summary>
    /// The card renders and no result or chart shows a broken number. The inputs themselves may hold
    /// "NaN". So only the results and the charts are searched.
    /// </summary>
    private static void AssertNoBrokenNumber(IRenderedComponent<DynamicComponent> card, string context)
    {
        Assert.NotEmpty(card.Markup);

        IEnumerable<string> shown = card.FindAll(".result-group .value").Select(cell => cell.TextContent)
            .Concat(card.FindAll("svg").Select(chart => chart.OuterHtml));

        foreach (string text in shown)
        {
            Assert.False(text.Contains("NaN") || text.Contains("Infinity"), $"{context} shows a broken number: {text}");
        }
    }

    private IRenderedComponent<DynamicComponent> RenderCard(CardEntry entry)
    {
        return Render<DynamicComponent>(parameters => parameters.Add(component => component.Type, entry.ComponentType));
    }

    private static IShareableCard Shareable(IRenderedComponent<DynamicComponent> card)
    {
        return (IShareableCard)card.Instance.Instance!;
    }

    private static string SaveInputs(IRenderedComponent<DynamicComponent> card)
    {
        return Shareable(card).SaveInputs().ToText();
    }

    /// <summary>
    /// The card calls StateHasChanged, so the inputs are set on the dispatcher of the renderer, like in the app.
    /// </summary>
    private static void LoadInputs(IRenderedComponent<DynamicComponent> card, ShareValues values)
    {
        card.InvokeAsync(() => Shareable(card).LoadInputs(values)).GetAwaiter().GetResult();
    }

    private static Dictionary<string, string> ReadPairs(string text)
    {
        return text.Split('&', StringSplitOptions.RemoveEmptyEntries)
            .Select(pair => pair.Split('=', 2))
            .ToDictionary(parts => Uri.UnescapeDataString(parts[0]), parts => Uri.UnescapeDataString(parts[1]));
    }
}

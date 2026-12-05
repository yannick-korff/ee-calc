using Bunit;
using EeCalc.Web.Cards;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;

namespace EeCalc.Web.Tests;

/// <summary>
/// The warning for an optional input that cannot be read. All cards word it the same way.
/// </summary>
public class OptionalInputWarningTests : BunitContext
{
    public OptionalInputWarningTests()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
        Services.AddSingleton<CardNavigator>();
    }

    [Fact]
    public void TheWarningAddsWhatTheCardLeavesOut()
    {
        Assert.Equal(
            "The frequency is not a number. Without it, the card leaves out the gain and the phase at f.",
            OptionalInputWarning.For("The frequency is not a number.", "the gain and the phase at f"));
    }

    /// <summary>
    /// Each card names its own consequence. The main results stay, so the message is a warning and the results are not stale.
    /// </summary>
    [Theory]
    [InlineData("filter-bode", "frequency=abc", "the gain and the phase at f")]
    [InlineData("impedance", "voltage=abc", "the current and the powers")]
    [InlineData("inductor", "current=abc", "the stored energy")]
    [InlineData("voltage-divider", "loadResistance=abc", "the load and computes the divider unloaded")]
    [InlineData("motor", "speed=abc", "the torque and the slip")]
    [InlineData("rectifier", "ripple=abc", "the needed capacitance")]
    public async Task AnUnreadableOptionalInputKeepsTheResultsAndSaysWhatIsLeftOut(string cardId, string inputs, string leftOut)
    {
        CardEntry entry = CardCatalog.All.Single(card => card.Id == cardId);
        IRenderedComponent<DynamicComponent> card =
            Render<DynamicComponent>(parameters => parameters.Add(component => component.Type, entry.ComponentType));

        await card.InvokeAsync(() => ((IShareableCard)card.Instance.Instance!).LoadInputs(ShareValues.Parse(inputs)));

        Assert.Empty(card.FindAll(".message.error"));
        Assert.Empty(card.FindAll(".results.stale"));
        Assert.Contains(card.FindAll(".message"), message => message.TextContent.Contains($"Without it, the card leaves out {leftOut}."));
    }
}

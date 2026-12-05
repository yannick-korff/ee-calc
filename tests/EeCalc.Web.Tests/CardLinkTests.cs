namespace EeCalc.Web.Tests;

public class CardLinkTests
{
    [Theory]
    [InlineData("https://example.org/ee-calc/", null, null)]
    [InlineData("https://example.org/ee-calc/#voltage-drop", "voltage-drop", null)]
    [InlineData("https://example.org/ee-calc/#voltage-drop?system=ThreePhase&length=50", "voltage-drop", "system=ThreePhase&length=50")]
    [InlineData("https://example.org/ee-calc/?utm=1#impedance", "impedance", null)]
    [InlineData("https://example.org/ee-calc/#voltage-drop?", "voltage-drop", "")]
    public void TheAddressGivesTheCardAndItsInputs(string address, string? expectedCardId, string? expectedInputs)
    {
        (string? cardId, string? inputs) = CardLink.Read(address);

        Assert.Equal(expectedCardId, cardId);
        Assert.Equal(expectedInputs, inputs);
    }

    [Fact]
    public void AHashHoldsTheCardAndOptionallyItsInputs()
    {
        Assert.Equal("impedance", CardLink.Hash("impedance"));
        Assert.Equal("impedance?resistance=2", CardLink.Hash("impedance", new ShareValues { ["resistance"] = "2" }));
    }

    [Fact]
    public void AHashCanBeReadBack()
    {
        string hash = CardLink.Hash("voltage-drop", new ShareValues { ["type"] = "ThreePhase", ["order"] = "3" });

        (string? cardId, string? inputs) = CardLink.Read("https://example.org/#" + hash);

        Assert.Equal("voltage-drop", cardId);
        Assert.Equal("ThreePhase", ShareValues.Parse(inputs!).Get("type", ""));
    }
}

using EeCalc.Web.Components;

namespace EeCalc.Web.Tests;

public class SubscriptTests
{
    [Fact]
    public void AnIndexAtTheEndIsLowered()
    {
        Assert.Equal([("Corner f", false), ("c", true)], Subscript.Split("Corner f_c"));
    }

    /// <summary>
    /// An index ends at the first character that is not a letter or a digit, here at the comma and at the end.
    /// </summary>
    [Fact]
    public void TwoIndicesEndAtTheCharacterAfterThem()
    {
        Assert.Equal(
            [("R ∥ R", false), ("L", true), (", 0.5/t", false), ("r", true)],
            Subscript.Split("R ∥ R_L, 0.5/t_r"));
    }

    [Fact]
    public void AnIndexInTheMiddleKeepsTheTextAfterIt()
    {
        Assert.Equal([("U", false), ("F", true), (" (V)", false)], Subscript.Split("U_F (V)"));
    }

    [Theory]
    [InlineData("Load R")]
    [InlineData("a _ b")]
    [InlineData("end_")]
    public void ATextWithoutIndexStaysAsItIs(string text)
    {
        Assert.Equal([(text, false)], Subscript.Split(text));
    }

    [Fact]
    public void AnEmptyTextHasNoParts()
    {
        Assert.Empty(Subscript.Split(""));
    }
}

using EeCalc.Core;

namespace EeCalc.Web.Tests;

public class ShareValuesTests
{
    public enum Shape
    {
        Round,
        Square,
        Triangle,
    }

    [Fact]
    public void SpecialCharactersSurviveTheWayThroughTheLink()
    {
        var values = new ShareValues
        {
            ["text"] = "60 & more = 100 % ?#+",
            ["unit"] = "dBµV",
            ["resistance"] = "kΩ",
            ["empty"] = "",
        };

        ShareValues parsed = ShareValues.Parse(values.ToText());

        Assert.Equal("60 & more = 100 % ?#+", parsed.Get("text", "fallback"));
        Assert.Equal("dBµV", parsed.Get("unit", "fallback"));
        Assert.Equal("kΩ", parsed.Get("resistance", "fallback"));
        Assert.Equal("", parsed.Get("empty", "fallback"));
    }

    [Fact]
    public void BrokenPartsOfALinkAreSkipped()
    {
        ShareValues parsed = ShareValues.Parse("junk&=x&value=%E0%A4%A&&order=3");

        Assert.Equal("fallback", parsed.Get("junk", "fallback"));
        Assert.Equal("3", parsed.Get("order", "fallback"));

        // A broken escape sequence is kept as it is instead of throwing.
        Assert.Equal("%E0%A4%A", parsed.Get("value", "fallback"));
    }

    [Fact]
    public void AMissingValueKeepsTheDefault()
    {
        ShareValues parsed = ShareValues.Parse("");

        Assert.Equal("100", parsed.Get("frequency", "100"));
        Assert.Equal("MHz", parsed.GetUnit("frequencyUnit", "MHz", UnitOption.Frequency));
        Assert.Equal(Shape.Square, parsed.GetEnum("shape", Shape.Square));
        Assert.Equal(3, parsed.GetInt("order", 3, 1, 10));
        Assert.True(parsed.GetBool("on", true));
    }

    [Fact]
    public void AUnitOutsideTheListKeepsTheDefault()
    {
        ShareValues parsed = ShareValues.Parse("good=kHz&wrongCase=khz&wrongList=nF");

        Assert.Equal("kHz", parsed.GetUnit("good", "MHz", UnitOption.Frequency));
        Assert.Equal("MHz", parsed.GetUnit("wrongCase", "MHz", UnitOption.Frequency));
        Assert.Equal("MHz", parsed.GetUnit("wrongList", "MHz", UnitOption.Frequency));
    }

    [Fact]
    public void AComplexInputSurvivesTheWayThroughTheLink()
    {
        var entry = new ComplexEntry(ComplexForm.Polar, "10", "−36.87");
        var values = new ShareValues();
        entry.Save(values, "z");

        var loaded = new ComplexEntry(ComplexForm.Cartesian, "1", "0");
        loaded.Load(ShareValues.Parse(values.ToText()), "z");

        Assert.Equal(ComplexForm.Polar, loaded.Form);
        Assert.Equal("10", loaded.FirstText);
        Assert.Equal("−36.87", loaded.SecondText);
    }

    [Theory]
    [InlineData("Triangle", Shape.Triangle)]
    [InlineData("2", Shape.Square)]
    [InlineData("Round,Triangle", Shape.Square)]
    [InlineData("triangle", Shape.Square)]
    [InlineData(" Triangle", Shape.Square)]
    [InlineData("Hexagon", Shape.Square)]
    public void AnEnumIsOnlyReadByItsExactName(string text, Shape expected)
    {
        ShareValues parsed = ShareValues.Parse("shape=" + Uri.EscapeDataString(text));

        Assert.Equal(expected, parsed.GetEnum("shape", Shape.Square));
    }

    [Fact]
    public void AnEnumValueThatTheCardDoesNotOfferKeepsTheDefault()
    {
        ShareValues parsed = ShareValues.Parse("shape=Triangle");

        Assert.Equal(Shape.Round, parsed.GetEnum("shape", Shape.Round, [Shape.Round, Shape.Square]));
    }

    [Theory]
    [InlineData("5", 5)]
    [InlineData("0", 3)]
    [InlineData("11", 3)]
    [InlineData("4.5", 3)]
    [InlineData("abc", 3)]
    public void AWholeNumberMustBeInItsRange(string text, int expected)
    {
        ShareValues parsed = ShareValues.Parse("order=" + text);

        Assert.Equal(expected, parsed.GetInt("order", 3, 1, 10));
    }

    [Theory]
    [InlineData("1", true)]
    [InlineData("0", false)]
    [InlineData("yes", false)]
    public void ACheckboxIsWrittenAsOneOrZero(string text, bool expected)
    {
        ShareValues parsed = ShareValues.Parse("on=" + text);

        Assert.Equal(expected, parsed.GetBool("on", false));
    }
}

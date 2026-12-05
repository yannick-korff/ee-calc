using Bunit;
using Microsoft.Extensions.DependencyInjection;
using EeCalc.Web.Pages;

namespace EeCalc.Web.Tests;

public class HomeTests : BunitContext
{
    public HomeTests()
    {
        // The page only reads the pins and the clipboard, which need no answer in a test.
        JSInterop.Mode = JSRuntimeMode.Loose;
        Services.AddSingleton<CardNavigator>();
    }

    [Fact]
    public void EveryCardIsOnThePageWithItsTitleAsHeading()
    {
        IRenderedComponent<Home> page = Render<Home>();

        foreach (CardEntry entry in CardCatalog.All)
        {
            var headings = page.FindAll($"#{entry.Id} h2");

            Assert.Single(headings);
            Assert.Equal(entry.Title, headings[0].TextContent.Trim());
        }
    }

    [Fact]
    public void AClickIntoACardSelectsItAndOnlyIt()
    {
        IRenderedComponent<Home> page = Render<Home>();

        page.Find("#ohms-law").Click();
        page.Find("#voltage-drop").Click();

        Assert.Contains("selected", page.Find("#voltage-drop").ClassList);
        Assert.DoesNotContain("selected", page.Find("#ohms-law").ClassList);
        Assert.Single(page.FindAll(".card-slot.selected"));
    }

    [Theory]
    [InlineData("Copy link to")]
    [InlineData("Share")]
    [InlineData("Pin")]
    public void TheButtonsOfACardSelectItToo(string buttonLabelStart)
    {
        IRenderedComponent<Home> page = Render<Home>();

        page.FindAll("#ohms-law .card-tool")
            .Single(button => button.GetAttribute("aria-label")!.StartsWith(buttonLabelStart))
            .Click();

        Assert.Equal("ohms-law", page.Find(".card-slot.selected").Id);
    }

    [Theory]
    [InlineData("#ohms-law .card input")]
    [InlineData("#ohms-law .card-tool[aria-label^='Share']")]
    [InlineData("#ohms-law .card-tool[aria-label^='Copy link to']")]
    public void TheAddressNamesOnlyTheSelectedCard(string clickedElement)
    {
        IRenderedComponent<Home> page = Render<Home>();

        page.Find(clickedElement).Click();

        // Also after "share", the address is …/#ohms-law and not the link with all inputs.
        var addressChange = JSInterop.Invocations["history.replaceState"].Last();
        Assert.Equal("#ohms-law", addressChange.Arguments[2]);
    }
}

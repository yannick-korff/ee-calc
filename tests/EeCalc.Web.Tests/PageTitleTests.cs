using System.Text.RegularExpressions;
using Bunit;
using Microsoft.Extensions.DependencyInjection;

namespace EeCalc.Web.Tests;

/// <summary>
/// The title of the tab follows the selected card, like the address. Without a selected card, it is the title of the home page.
/// </summary>
public class PageTitleTests : BunitContext
{
    public PageTitleTests()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
        Services.AddSingleton<CardNavigator>();
    }

    [Fact]
    public async Task SelectingACardPutsItsTitleFirst()
    {
        CardNavigator navigator = Services.GetRequiredService<CardNavigator>();

        await navigator.SelectAsync("resonance");

        Assert.Equal("Resonant circuit – EE Calc", LastTitle());
    }

    [Fact]
    public async Task ATitleIsSetOnceAndFollowsTheNextCard()
    {
        CardNavigator navigator = Services.GetRequiredService<CardNavigator>();

        await navigator.SelectAsync("resonance");
        await navigator.SelectAsync("resonance");
        await navigator.SelectAsync("impedance");

        Assert.Equal(2, JSInterop.Invocations["eeNavigation.setTitle"].Count);
        Assert.Equal($"{CardCatalog.All.Single(card => card.Id == "impedance").Title} – EE Calc", LastTitle());
    }

    [Fact]
    public void WithoutASelectedCardTheHomeTitleHolds()
    {
        Assert.Equal(CardNavigator.HomeTitle, CardNavigator.TitleFor(null));
        Assert.Null(Services.GetRequiredService<CardNavigator>().SelectedCard);
        Assert.Empty(JSInterop.Invocations["eeNavigation.setTitle"]);
    }

    /// <summary>
    /// A tab shows about 60 characters before it cuts the title off, and a search result about the same.
    /// </summary>
    [Fact]
    public void TheHomeTitleIsShortAndNamesTheApp()
    {
        Assert.True(CardNavigator.HomeTitle.Length < 60, CardNavigator.HomeTitle);
        Assert.StartsWith("EE Calc – ", CardNavigator.HomeTitle);
    }

    /// <summary>
    /// index.html shows the title before the app has loaded, and a link preview reads og:title from it.
    /// Both must say the same as the app.
    /// </summary>
    [Fact]
    public void IndexHtmlHasTheHomeTitleAndALinkPreview()
    {
        string html = File.ReadAllText(Path.Combine(FindRepositoryRoot(), "src", "EeCalc.Web", "wwwroot", "index.html"));

        Assert.Contains($"<title>{CardNavigator.HomeTitle}</title>", html);
        Assert.Contains($"<meta property=\"og:title\" content=\"{CardNavigator.HomeTitle}\" />", html);
        Assert.Contains("<meta property=\"og:type\" content=\"website\" />", html);
        Assert.Matches(new Regex("<meta property=\"og:url\" content=\"https://[^\"]+/\" />"), html);

        string description = Regex.Match(html, "<meta name=\"description\" content=\"([^\"]+)\" />").Groups[1].Value;
        Assert.NotEmpty(description);
        Assert.Contains($"<meta property=\"og:description\" content=\"{description}\" />", html);
    }

    private string LastTitle()
    {
        return (string)JSInterop.Invocations["eeNavigation.setTitle"][^1].Arguments[0]!;
    }

    private static string FindRepositoryRoot()
    {
        DirectoryInfo? directory = new(AppContext.BaseDirectory);

        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "EeCalc.slnx")))
        {
            directory = directory.Parent;
        }

        return directory?.FullName ?? throw new DirectoryNotFoundException("EeCalc.slnx was not found above the test folder.");
    }
}

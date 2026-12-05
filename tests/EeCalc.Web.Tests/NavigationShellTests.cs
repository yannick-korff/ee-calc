using Bunit;
using Microsoft.Extensions.DependencyInjection;
using EeCalc.Web.Layout;

namespace EeCalc.Web.Tests;

public class NavigationShellTests : BunitContext
{
    public NavigationShellTests()
    {
        // The bar only registers its keys in the browser, which needs no answer in a test.
        JSInterop.Mode = JSRuntimeMode.Loose;
        Services.AddSingleton<CardNavigator>();
    }

    [Fact]
    public async Task ThePathShowsTheSelectedCard()
    {
        IRenderedComponent<NavigationShell> bar = Render<NavigationShell>();
        CardNavigator navigator = Services.GetRequiredService<CardNavigator>();

        Assert.Equal("~/ee-calc", PathText(bar));

        await bar.InvokeAsync(() => navigator.SelectAsync("resonance"));

        Assert.Equal("~/ee-calc/ac/resonance", PathText(bar));
    }

    private static string PathText(IRenderedComponent<NavigationShell> bar)
    {
        return string.Concat(bar.Find(".nav-path").TextContent.Where(character => !char.IsWhiteSpace(character)));
    }
}

using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using EeCalc.Web;

// The app only calculates in the browser and loads no data. The only service is the navigation
// between the cards, which the page and the bar at the top share.
var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");

builder.Services.AddSingleton<CardNavigator>();

await builder.Build().RunAsync();

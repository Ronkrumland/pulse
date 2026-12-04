using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using Pulse.Web;
using Pulse.Web.Services;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");

var configuredApiBase = builder.Configuration["ApiBaseUrl"];
var apiBaseUri = !string.IsNullOrWhiteSpace(configuredApiBase)
    ? new Uri(configuredApiBase.TrimEnd('/') + "/")
    : new Uri(builder.HostEnvironment.BaseAddress);

builder.Services.AddScoped(_ => new HttpClient { BaseAddress = apiBaseUri });
builder.Services.AddScoped<PreferencesService>();
builder.Services.AddScoped<PulseApiClient>();
builder.Services.AddScoped<PulseStateService>();

await builder.Build().RunAsync();

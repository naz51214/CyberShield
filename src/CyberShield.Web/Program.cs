using CyberShield.Shared;
using CyberShield.Shared.Services;
using CyberShield.Web.Services;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;

// PWA host (Blazor WebAssembly). All screens come from CyberShield.Shared.
var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<Routes>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");

// API address from wwwroot/appsettings.json (change it after deployment).
var apiBaseUrl = builder.Configuration["ApiBaseUrl"] ?? "http://localhost:5092/";

builder.Services.AddCyberShieldShared(apiBaseUrl);
builder.Services.AddScoped<ITokenStore, LocalStorageTokenStore>();
builder.Services.AddScoped<ILocalReportStore, NoLocalReportStore>(); // the browser is always online

await builder.Build().RunAsync();

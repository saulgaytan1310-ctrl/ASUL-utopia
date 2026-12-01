using ASUL.Core.Simulation;
using ASUL.Infrastructure.Persistence;
using ASUL.Web;
using ASUL.Web.Services;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;

WebAssemblyHostBuilder builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");
builder.Services.AddSingleton<SimulationSession>();
builder.Services.AddSingleton<JsonSimulationRepository>();
await builder.Build().RunAsync();

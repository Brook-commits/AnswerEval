using HandwrittenEvaluator.Core.Services;
using HandwrittenEvaluator.Web;
using HandwrittenEvaluator.Web.Services;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");

builder.Services.AddScoped(_ => new HttpClient());
builder.Services.AddScoped<ClaudeEvaluator>();
builder.Services.AddScoped<AppState>();

await builder.Build().RunAsync();

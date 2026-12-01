using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using Sonora;
using Sonora.Services;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<App>("#app");
builder.Services.AddScoped(_ => new HttpClient { Timeout = TimeSpan.FromSeconds(25) });
builder.Services.AddScoped<MusicService>();
await builder.Build().RunAsync();

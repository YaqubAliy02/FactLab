using FactLab.EldSimulator;
using Microsoft.Extensions.Options;

// A small background program that pretends to be the ELD devices in our trucks.
// Settings come from environment variables, e.g. Simulator__ApiBaseUrl=http://nginx
var builder = Host.CreateApplicationBuilder(args);

builder.Services.Configure<SimulatorOptions>(builder.Configuration.GetSection(SimulatorOptions.Section));
builder.Services.AddHttpClient("api", (sp, client) =>
{
    var options = sp.GetRequiredService<IOptions<SimulatorOptions>>().Value;
    client.BaseAddress = new Uri(options.ApiBaseUrl);
    client.Timeout = TimeSpan.FromSeconds(5);
});
builder.Services.AddHostedService<SimulatorWorker>();

builder.Build().Run();

using Microsoft.Extensions.Configuration;
using SyncnetPlatform.Extensions.Options;
using OpenTelemetry.Exporter;
using SyncnetPlatform.ApplicationBuilder;


SyncnetFrontApplicationBuilder builder = SyncnetApplicationBuilder.CreateFrontBuilder(args);

builder.ConfigureFront(options =>
{
    if (builder.Configuration.GetSection("ConnectionStrings:telemetry").Exists())
    {
        options.TelemetryConfigure = option =>
        {
            builder.Configuration.GetSection("ConnectionStrings:telemetry:logging").Bind(option.Logging);
            builder.Configuration.GetSection("ConnectionStrings:telemetry:metric").Bind(option.Metric);
            builder.Configuration.GetSection("ConnectionStrings:telemetry:trace").Bind(option.Trace);
        }; 
    }
});

SyncnetFrontApplication syncnetFrontApp = builder.Build();
await syncnetFrontApp.RunAsync();

using OpenTelemetry.Exporter;
using Silo.Player;
using SyncnetPlatform.Actors;
using SyncnetPlatform.ApplicationBuilder;
using SyncnetPlatform.Extensions.Options;
using Silo.TttGame.Models;

var builder = SyncnetApplicationBuilder.CreateActorBuilder(args);
builder.ConfigureActor(option =>
{
    // TttGamePlayerDataExtendCreater : Player extend data creation on the database
    // TttGamePlayerExtendData: Extended player data for user's needs.
    // TttGamePlayerBehavior: Player logic for user game.
    option.UsePlayerDataExtend<TttGamePlayerDataExtendDefinition, TttGamePlayerExtendData, TttGamePlayerBehavior>();
    option.UsePlayRoom<TttGamePlayRoomState, TttGamePlayRoomCustomBehavior>();
    
    option.AutoMigrateDatabase = builder.Configuration.GetValue("AutoMigrateDatabase", true);
    if (Enum.TryParse(builder.Configuration["DeploymentTarget"], ignoreCase: true, out SyncnetDeploymentTarget deploymentTarget))
    {
        option.DeploymentTarget = deploymentTarget;
    }
    if(builder.Configuration.GetSection("ConnectionStrings:telemetry").Exists())
    {
        option.TelemetryConfigure = telemetryOption =>
        {
            builder.Configuration.GetSection("ConnectionStrings:telemetry:logging").Bind(telemetryOption.Logging);
            builder.Configuration.GetSection("ConnectionStrings:telemetry:metric").Bind(telemetryOption.Metric);
            builder.Configuration.GetSection("ConnectionStrings:telemetry:trace").Bind(telemetryOption.Trace);
        };
    }
});

SyncnetActorApplication syncnetActorApp = builder.Build();
await syncnetActorApp.RunAsync();

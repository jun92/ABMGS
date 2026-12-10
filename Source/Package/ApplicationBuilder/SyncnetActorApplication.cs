using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.Extensions.Logging;
using SyncnetPlatform.ApplicationBuilder.Options;
using SyncnetPlatform.Extensions;
using System.Threading.Tasks;

namespace SyncnetPlatform.ApplicationBuilder;

public partial class SyncnetActorApplication(WebApplication app, SyncnetBuilderOptions options)
{
    public WebApplication WebApplication => app;

    public async Task RunAsync()
    {
        if(options.AutoMigrateDatabase)
        {
            app.SyncnetDbMigrate();
        }
        app.MapHealthChecks("/health");
        app.MapHealthChecks("/alive", new HealthCheckOptions
        {
            Predicate = r => r.Tags.Contains("live")
        });
        LogSyncnetActorSiloApplicationInitialized(app.Logger, app.Environment.ApplicationName, app.Environment.EnvironmentName);
        await app.RunAsync();
    }

    [LoggerMessage(LogLevel.Information, "Syncnet Actor (Silo) Application initialized for {ApplicationName} in {EnvironmentName}")]
    static partial void LogSyncnetActorSiloApplicationInitialized(ILogger logger, string applicationName, string environmentName);
}

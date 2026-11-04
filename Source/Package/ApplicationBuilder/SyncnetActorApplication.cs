using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Logging;
using SyncnetPlatform.ApplicationBuilder.Options;
using SyncnetPlatform.Extensions;
using System.Threading.Tasks;

namespace SyncnetPlatform.ApplicationBuilder;

public class SyncnetActorApplication(WebApplication app, SyncnetBuilderOptions options)
{
    public WebApplication WebApplication => app;

    public async Task RunAsync()
    {
        if(options.AutoMigrateDatabase)
        {
            app.SyncnetDbMigrate();
        }
        app.Logger.LogInformation("Syncnet Actor (Silo) Application initialized for {ApplicationName} in {EnvironmentName}",
            app.Environment.ApplicationName,
            app.Environment.EnvironmentName);
        await app.RunAsync();
    }
}

using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Logging;
using SyncnetPlatform.ApplicationBuilder.Options;
using SyncnetPlatform.Extensions;
using System.Threading.Tasks;

namespace SyncnetPlatform.ApplicationBuilder;

public class SyncnetActorApplication
{
    private readonly WebApplication _app;
    private readonly SyncnetBuilderOptions _options;
    public WebApplication WebApplication => _app;
    public SyncnetActorApplication(WebApplication app, SyncnetBuilderOptions options)
    {
        _app = app;
        _options = options;
    }


    public async Task RunAsync()
    {
        if(_options.AutoMigrateDatabase)
        {
            _app.SyncnetDbMigrate();
        }
        _app.Logger.LogInformation("Syncnet Actor (Silo) Application initialized for {ApplicationName} in {EnvironmentName}",
            _app.Environment.ApplicationName,
            _app.Environment.EnvironmentName);
        await _app.RunAsync();
    }
}

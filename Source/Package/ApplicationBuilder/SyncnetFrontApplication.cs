using Microsoft.AspNetCore.Builder;
using SyncnetPlatform.ApplicationBuilder.Options;
using SyncnetPlatform.Extensions;
using System.Threading.Tasks;

namespace SyncnetPlatform.ApplicationBuilder;

public class SyncnetFrontApplication(WebApplication app, SyncnetBuilderOptions options)
{
    private readonly SyncnetBuilderOptions _options = options;
    public WebApplication WebApplication => app;

    public async Task RunAsync()
    {
        app.UseFrontendSyncnetPlatform();
        await app.RunAsync();
    }
}
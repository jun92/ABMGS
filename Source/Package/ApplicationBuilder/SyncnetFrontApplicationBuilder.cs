using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using SyncnetPlatform.ApplicationBuilder.Options;
using SyncnetPlatform.Extensions;
using System;

namespace SyncnetPlatform.ApplicationBuilder;

public class SyncnetFrontApplicationBuilder(string[] args)
    : SyncnetBaseApplicationBuilder<SyncnetFrontApplicationBuilder, SyncnetFrontApplication>(args)
{
    private readonly SyncnetBuilderOptions _options = new();

    public SyncnetFrontApplicationBuilder ConfigureFront(Action<SyncnetBuilderOptions> optionAction)
    {
        optionAction(_options);
        return this;
    }

    public override SyncnetFrontApplication Build()
    {
        Builder.Services.AddControllers();
        Builder.AddSyncnetPlatformClient(_options.LoggerConfigure, _options.TelemetryConfigure);
        WebApplication webApp = Builder.Build();
        return new SyncnetFrontApplication(webApp, _options);
        
    }
}

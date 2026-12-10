using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using SyncnetPlatform.Actors;
using SyncnetPlatform.ApplicationBuilder.Options;
using SyncnetPlatform.Databases;
using SyncnetPlatform.Extensions;
using SyncnetPlatform.GameData;
using SyncnetPlatform.Interfaces.Actors;
using System;
using System.Reflection;

namespace SyncnetPlatform.ApplicationBuilder;

public class SyncnetActorApplicationBuilder(string[] args)
    : SyncnetBaseApplicationBuilder<SyncnetActorApplicationBuilder, SyncnetActorApplication>(args)
{
    private readonly SyncnetBuilderOptions _options = new();

    public SyncnetActorApplicationBuilder ConfigureActor(Action<SyncnetBuilderOptions> options)
    {
        options(_options);
        return this;
    }

    public override SyncnetActorApplication Build()
    {
        var entryAssembly = Assembly.GetEntryAssembly();
        if (entryAssembly == null || entryAssembly.GetName().Name == "ef")
        {
            entryAssembly = Assembly.GetCallingAssembly();
        }
        
        // Game Data registion initiate first.
        _options.GameDataRegistrar?.Invoke(Builder.Services, Builder.Configuration);
        
        //Builder.AddSyncnetPlatformSilo(_options.LoggerConfigure, _options.TelemetryConfigure, entryAssembly.GetName().Name);
        Builder.AddSyncnetPlatformSilo(
            _options.LoggerConfigure,
            _options.TelemetryConfigure,
            entryAssembly.GetName().Name,
            _options.DeploymentTarget,
            _options.SiloConfigure);

        // Player data extend feature enabled.
        if(_options is
           {
               PlayerDataExtendDefinitionType: { } playerDataExtendDefinitionType, 
               PlayerDataExtendType: { } playerDataExtendType, 
               PlayerCustomBehaviorType: { } playerCustomBehaviorType
           })
        {
            Builder.Services.AddTransient(typeof(IPlayerDataExtendDefinition), playerDataExtendDefinitionType);
            Builder.Services.AddTransient(typeof(IPlayerCustomBehavior), playerCustomBehaviorType);
            Builder.Services.AddTransient(typeof(IPlayerDataExtend), playerDataExtendType);
        }
        
        // Play room feature enabled
        if (_options is
            {
                PlayRoomCustomStateType: { } playRoomCustomStateType, 
                PlayRoomCustomEventHandlerType: { } playRoomCustomEventHandlerType
            })
        {
            Builder.Services.AddTransient(typeof(IPlayRoomCustomEventHandler), playRoomCustomEventHandlerType);
            Builder.Services.AddTransient(typeof(IPlayRoomCustomState), playRoomCustomStateType);
        }
        WebApplication webApp = Builder.Build();
        return new SyncnetActorApplication(webApp, _options);
    }
}

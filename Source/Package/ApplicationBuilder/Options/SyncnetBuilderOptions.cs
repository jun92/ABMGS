using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Npgsql;
using Orleans.Hosting;
using SyncnetPlatform.Actors;
using SyncnetPlatform.Databases;
using SyncnetPlatform.Extensions.Options;
using SyncnetPlatform.GameData;
using SyncnetPlatform.Interfaces.Actors;
using SyncnetPlatform.Utils;
using System;

namespace SyncnetPlatform.ApplicationBuilder.Options;

public class SyncnetBuilderOptions
{
    public Action<SyncnetTelemetryOption>? TelemetryConfigure { get; set; } = null;
    public Action<SyncnetLoggerOption>? LoggerConfigure { get; set; } = null;
    public Action<ISiloBuilder>? SiloConfigure { get; set; } = null;
    public SyncnetDeploymentTarget DeploymentTarget { get; set; } = SyncnetDeploymentTarget.Default;
    public bool AutoMigrateDatabase { get; set; } = false;

    public SyncnetBuilderOptions UseKubernetesDeployment()
    {
        DeploymentTarget = SyncnetDeploymentTarget.Kubernetes;
        return this;
    }

    public Type? PlayerDataExtendDefinitionType { get; private set; } = null;
    public Type? PlayerDataExtendType { get; private set; } = null;
    public Type? PlayerCustomBehaviorType { get; private set; } = null;

    public void UsePlayerDataExtend<TExtendDefinitionType, TExtendDataStateType, TExtendDataBehaviorType>() 
        where TExtendDefinitionType : class, IPlayerDataExtendDefinition
        where TExtendDataStateType : class, IPlayerDataExtend
        where TExtendDataBehaviorType : class, IPlayerCustomBehavior
    {
        PlayerDataExtendDefinitionType = typeof(TExtendDefinitionType);
        PlayerDataExtendType = typeof(TExtendDataStateType);
        PlayerCustomBehaviorType = typeof(TExtendDataBehaviorType);
    }
    
    // play room's custom state
    public Type? PlayRoomCustomStateType { get; private set; } = null;
    public Type? PlayRoomCustomEventHandlerType { get; private set; } = null;
    public void UsePlayRoom<TPlayRoomCustomStateType, TPlayRoomCustomEventHandlerType>() 
        where TPlayRoomCustomStateType : class, IPlayRoomCustomState
        where TPlayRoomCustomEventHandlerType : class, IPlayRoomCustomEventHandler
    {
        PlayRoomCustomStateType = typeof(TPlayRoomCustomStateType);
        PlayRoomCustomEventHandlerType = typeof(TPlayRoomCustomEventHandlerType);
    }
    
    //Game Data 
    internal Action<IServiceCollection, IConfiguration>? GameDataRegistrar { get; private set; }

    public void UseGameData<TContext>(Action<GameDataOptions>? configure = null) 
        where TContext : GameDataContext, new()
    {
        GameDataRegistrar = (services, configuration) =>
        {
            string connectionString = configuration.GetConnectionString(Constants.Database.PostgresConnectionName)
                ?? throw new InvalidOperationException(
                    $"Connection string '{Constants.Database.PostgresConnectionName}' is not set.");

            NpgsqlConnectionStringBuilder csBuilder = new(connectionString);
            if (csBuilder.KeepAlive == 0)
            {
                csBuilder.KeepAlive = 30;
            }

            services.TryAddSingleton<NpgsqlDataSource>(_ =>
                new NpgsqlDataSourceBuilder(csBuilder.ConnectionString)
                    .EnableDynamicJson()
                    .Build());

            services.AddGameData<TContext>(
                (sp, opt) => opt.UseNpgsql(sp.GetRequiredService<NpgsqlDataSource>()),
                gameDataOptions =>
                {
                    configuration.GetSection("GameData").Bind(gameDataOptions);
                    configure?.Invoke(gameDataOptions);
                });
        };
    }
}

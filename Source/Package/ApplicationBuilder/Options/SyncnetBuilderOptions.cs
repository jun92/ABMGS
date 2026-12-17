using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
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
    public bool AutoMigrateDatabase { get; set; } = false;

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

    public void UseGameData<TContext>(Action<GameDataHotReloadOptions>? configureHotReload = null) 
        where TContext : GameDataContext, new()
    {
        GameDataRegistrar = (services, configuration) =>
        {
            string connectionString = configuration.GetConnectionString(Constants.Database.PostgresConnectionName)
                ?? throw new InvalidOperationException($"connection string {nameof(Constants.Database.PostgresConnectionName)} not set)");
            NpgsqlDataSource dataSource = new NpgsqlDataSourceBuilder(connectionString)
                .EnableDynamicJson().Build();
            services.AddSingleton(dataSource);
            services.AddGameData<TContext>(opt => opt.UseNpgsql(dataSource), configureHotReload);
        };
    }
}

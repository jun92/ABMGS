using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace SyncnetPlatform.GameData;

public static class GameDataExtensions
{
    public static IServiceCollection AddGameData<TContext>(
        this IServiceCollection services, 
        Action<DbContextOptionsBuilder> configureDbContext,
        Action<GameDataHotReloadOptions>? configureHotReload = null) where TContext : GameDataContext, new()
    {
        GameDataHotReloadOptions hotReloadOptions = new();
        configureHotReload?.Invoke(hotReloadOptions);
        services.AddSingleton(hotReloadOptions);
        services.AddSingleton<GameDataSyncStateTracker>();
        services.AddPooledDbContextFactory<GameDataDbContext<TContext>>(configureDbContext);
        services.AddSingleton<TContext>(sp =>
        {
            TContext context = new();
            context.Initialize<GameDataDbContext<TContext>>(sp);
            return context;
        });

        services.AddSingleton<GameDataContext>(sp => sp.GetRequiredService<TContext>());
        services.AddHostedService<GameDataDbContextInitializer>();
        services.AddHostedService<PostgresGameDataHotReloadService>();
    
        return services;
    }
}

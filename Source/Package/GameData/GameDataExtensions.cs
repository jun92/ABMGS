using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace SyncnetPlatform.GameData;

public static class GameDataExtensions
{
    public static IServiceCollection AddGameData<TContext>(
        this IServiceCollection services, 
        Action<DbContextOptionsBuilder> configureDbContext,
        Action<GameDataOptions>? configureOptions = null) where TContext : GameDataContext, new()
    {
        return services.AddGameData<TContext>((_, opt) => configureDbContext(opt), configureOptions);
    }

    public static IServiceCollection AddGameData<TContext>(
        this IServiceCollection services,
        Action<IServiceProvider, DbContextOptionsBuilder> configureDbContext,
        Action<GameDataOptions>? configureOptions = null) where TContext : GameDataContext, new()
    {
        GameDataOptions options = new();
        configureOptions?.Invoke(options);
        options.Validate();

        services.AddSingleton(options);
        services.AddSingleton<GameDataSyncStateTracker>();
        services.AddPooledDbContextFactory<GameDataDbContext<TContext>>(configureDbContext);
        services.AddSingleton<TContext>(sp =>
        {
            TContext context = new();
            context.Initialize<GameDataDbContext<TContext>>(sp);
            return context;
        });

        services.AddSingleton<GameDataContext>(sp => sp.GetRequiredService<TContext>());

        if (options.LoadOnStartup)
        {
            services.AddHostedService<GameDataDbContextInitializer>();
        }

        if (options.HotReload.Enabled)
        {
            services.AddHostedService<PostgresGameDataHotReloadService>();
        }
    
        return services;
    }
}

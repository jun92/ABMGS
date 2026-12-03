using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace SyncnetPlatform.GameData;

public static class GameDataExtensions
{
    public static IServiceCollection AddGameData<TContext>(
        this IServiceCollection services, 
        Action<DbContextOptionsBuilder> configureDbContext) where TContext : GameDataContext, new()
    {
        services.AddPooledDbContextFactory<GameDataDbContext<TContext>>(configureDbContext);
        services.AddSingleton<TContext>(sp =>
        {
            TContext context = new();
            context.Initialize<GameDataDbContext<TContext>>(sp);
            return context;
        });

        services.AddSingleton<GameDataContext>(sp => sp.GetRequiredService<TContext>());
        services.AddHostedService<GameDataDbContextInitializer>();
    
        return services;
    }
}

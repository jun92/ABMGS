using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SyncnetPlatform.GameData.Interfaces;
using System.Reflection;

namespace SyncnetPlatform.GameData;
public abstract class GameDataContext
{
    private readonly List<IGameDataLoadable> _gameDataLoadables = [];
    internal IReadOnlyList<IGameDataLoadable> GameDataLoadables => _gameDataLoadables;

    internal void Initialize<TDbContext>(IServiceProvider serviceProvider) where TDbContext : DbContext
    {
        PropertyInfo[] props = GetType().GetProperties(BindingFlags.Public | BindingFlags.Instance);

        foreach (PropertyInfo prop in props)
        {
            Type propType = prop.PropertyType;
            if (!propType.IsGenericType || propType.GetGenericTypeDefinition() != typeof(IGameDataStore<,>)) continue;
            Type[] genericArgs = propType.GetGenericArguments(); // [TKey, TEntity]
            Type entityType = genericArgs[1];
            if (entityType.GetCustomAttribute<GameDataTableAttribute>() is null) continue;
        
            Type customLoaderType = typeof(IGameDataLoader<>).MakeGenericType(entityType);
            object? loader = serviceProvider.GetService(customLoaderType);
            if (loader is null)
            {
                Type efLoaderType = typeof(EfCoreGameDataLoader<,>).MakeGenericType(typeof(TDbContext), entityType);
                loader = ActivatorUtilities.CreateInstance(serviceProvider, efLoaderType);
            }
        
            Type storeType = typeof(GameDataStore<,>).MakeGenericType(genericArgs);
            IGameDataLoadable store = (IGameDataLoadable)Activator.CreateInstance(storeType, loader)!;
            prop.SetValue(this, store);
            _gameDataLoadables.Add(store);
        }
    }

    public Task ReloadAllAsync(CancellationToken cancellationToken = default)
    {
        return Task.WhenAll(_gameDataLoadables.Select(x => x.LoadAsync(cancellationToken)));
    }
}

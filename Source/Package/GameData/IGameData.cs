
using Microsoft.EntityFrameworkCore;
using System.Collections.Frozen;
using System.Reflection;

namespace SyncnetPlatform.GameData;

public interface IGameData<out TKey> where TKey : notnull
{
    TKey Id { get;  }
}

public interface IGameDataStore<in TKey, TEntity> where TKey : notnull where TEntity : IGameData<TKey>
{
    TEntity Get(TKey id);
    bool TryGet(TKey id, out TEntity entity);
    IReadOnlyCollection<TEntity> GetAll();
}

public interface IGameDataLoader<TEntity> where TEntity : class
{
    Task<IEnumerable<TEntity>> FetchAllAsync(CancellationToken cancellationToken = default);
    
}

internal interface IGameDataLoadable
{
    string Name { get; }
    Task LoadAsync(CancellationToken cancellationToken = default);
}

[AttributeUsage(AttributeTargets.Property)]
public sealed class GameDataTableAttribute() : Attribute;


internal sealed class GameDataStore<TKey, TEntity>(
    IGameDataLoader<TEntity> gameDataLoader) 
    : IGameDataStore<TKey, TEntity>, IGameDataLoadable 
    where TKey: notnull 
    where TEntity: class, IGameData<TKey> 
{
    private volatile FrozenDictionary<TKey, TEntity> _cache = FrozenDictionary<TKey, TEntity>.Empty;
    public string Name => typeof(TEntity).Name;
    public async Task LoadAsync(CancellationToken cancellationToken = default)
    {
        IEnumerable<TEntity> items = await gameDataLoader.FetchAllAsync(cancellationToken);
        _cache = items.ToFrozenDictionary(x => x.Id);
    }
    
    public TEntity Get(TKey id) 
        => _cache.TryGetValue(id, out TEntity? entity) ? entity : throw new KeyNotFoundException();
    public bool TryGet(TKey id, out TEntity entity) 
        => _cache.TryGetValue(id, out entity!);
    public IReadOnlyCollection<TEntity> GetAll() 
        => _cache.Values;
}

public sealed class EfCoreGameDataLoader<TDbContext, TEntity>(
    IDbContextFactory<TDbContext> dbContextFactory)
    : IGameDataLoader<TEntity>
    where TDbContext : DbContext
    where TEntity : class, IGameData<TEntity>
{
    public async Task<IEnumerable<TEntity>> FetchAllAsync(CancellationToken cancellationToken = default)
    {
        await using TDbContext dbContext = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        return 
            await dbContext
                .Set<TEntity>()
                .AsNoTracking()
                .ToListAsync(cancellationToken);
    }
}

public abstract class GameDataContext
{
    private readonly List<IGameDataLoadable> _gameDataLoadables = [];
    internal IReadOnlyList<IGameDataLoadable> GameDataLoadables => _gameDataLoadables;

    internal void Initialize<TDbContext>(IServiceProvider serviceProvider) where TDbContext : DbContext
    {
        var props = GetType().GetProperties(BindingFlags.Public | BindingFlags.Instance);
        foreach (var prop in props)
        {
            if (prop.GetCustomAttributes<GameDataTableAttribute>() is null) continue;
            
            var propType = prop.PropertyType;
            if (propType.IsGenericType || propType.GetGenericTypeDefinition() == typeof(IGameDataStore<,>)) continue;
            
            var genericArgs = propType.GetGenericArguments();
            var entityType = genericArgs[1];

            var customLoaderType = typeof(IGameDataLoader<>).MakeGenericType(entityType);
            var loader = serviceProvider.GetService(customLoaderType) as IGameDataLoader;

            if (loader is null)
            {
                var efLoaderType = typeof(EfCoreGameDataLoader<,>).MakeGenericType(entityType);
                loader = Activator.CreateInstance(efLoaderType) as IGameDataLoader;
            }

            var storeType = typeof(IGameDataStore<,>).MakeGenericType(genericArgs);
            var store = (IGameDataLoadable)Activator.CreateInstance(storeType, loader)!;
            
            prop.SetValue(this, store);
            _gameDataLoadables.Add(store);
        }
    }

    public Task ReloadAllAsync(CancellationToken cancellationToken = default)
    {
        return Task.WhenAll(_gameDataLoadables.Select(x => x.LoadAsync(cancellationToken)));
    }
}
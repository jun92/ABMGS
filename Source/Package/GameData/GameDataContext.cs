using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SyncnetPlatform.GameData.Interfaces;
using System.Reflection;

namespace SyncnetPlatform.GameData;
public abstract class GameDataContext
{
    private readonly List<IGameDataLoadable> _gameDataLoadables = [];
    private readonly Dictionary<string, IGameDataLoadable>
        _loadablesByTableName = new(StringComparer.OrdinalIgnoreCase);
    internal IReadOnlyList<IGameDataLoadable> GameDataLoadables => _gameDataLoadables;
    internal IReadOnlyDictionary<string, IGameDataLoadable> LoadablesByTableName => _loadablesByTableName;

    internal void Initialize<TDbContext>(IServiceProvider serviceProvider) where TDbContext : DbContext
    {
        PropertyInfo[] props = GetType().GetProperties(BindingFlags.Public | BindingFlags.Instance);

        foreach (PropertyInfo prop in props)
        {
            Type propType = prop.PropertyType;
            if (!propType.IsGenericType || propType.GetGenericTypeDefinition() != typeof(IGameDataStore<,>)) continue;
            Type[] genericArgs = propType.GetGenericArguments(); // [TKey, TEntity]
            Type entityType = genericArgs[1];
            
            GameDataTableAttribute? tableAttr = entityType.GetCustomAttribute<GameDataTableAttribute>();
            if (tableAttr is null) continue;
        
            Type customLoaderType = typeof(IGameDataLoader<>).MakeGenericType(entityType);
            object? loader = serviceProvider.GetService(customLoaderType);
            if (loader is null)
            {
                Type efLoaderType = typeof(EfCoreGameDataLoader<,>).MakeGenericType(typeof(TDbContext), entityType);
                loader = ActivatorUtilities.CreateInstance(serviceProvider, efLoaderType);
            }
            
            string tableName = string.IsNullOrWhiteSpace(tableAttr.TableName) 
                ? entityType.Name 
                : tableAttr.TableName;
            string? expectedSchemaFingerprint = entityType.GetField("SchemaFingerprint",
                BindingFlags.Public | BindingFlags.Static)?.GetRawConstantValue() as string;
        
            Type storeType = typeof(GameDataStore<,>).MakeGenericType(genericArgs);
            
            IGameDataLoadable store = (IGameDataLoadable)Activator.CreateInstance(
                storeType, loader, tableName, tableAttr.Schema, expectedSchemaFingerprint)!;
            prop.SetValue(this, store);
            _gameDataLoadables.Add(store);
            _loadablesByTableName[tableName] = store;
        }
    }

    public Task ReloadAllAsync(CancellationToken cancellationToken = default)
    {
        return Task.WhenAll(_gameDataLoadables.Select(x => x.LoadAsync(cancellationToken)));
    }

    public Task ReloadTableAsync(string tableName, CancellationToken cancellationToken = default)
    {
        if (!_loadablesByTableName.TryGetValue(tableName, out IGameDataLoadable? store))
        {
            throw new KeyNotFoundException($"Game data table '{tableName}' is not registered in {GetType().Name}.");
        }
        return store.LoadAsync(cancellationToken);
    }

    public Task ReloadTablesAsync(IEnumerable<string> tableNames, CancellationToken cancellationToken = default)
    {
        List<Task> tasks = [];
        foreach (string tableName in tableNames.Distinct(StringComparer.OrdinalIgnoreCase))
        {
            if (_loadablesByTableName.TryGetValue(tableName, out IGameDataLoadable? store))
            {
                tasks.Add(store.LoadAsync(cancellationToken));
            }
        }
        return Task.WhenAll(tasks);
    }
}

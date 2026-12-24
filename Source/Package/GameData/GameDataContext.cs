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
    private GameDataSyncStateTracker? _syncStateTracker;
    private GameDataOptions? _options;

    internal IReadOnlyList<IGameDataLoadable> GameDataLoadables => _gameDataLoadables;
    internal IReadOnlyDictionary<string, IGameDataLoadable> LoadablesByTableName => _loadablesByTableName;

    internal void Initialize<TDbContext>(IServiceProvider serviceProvider) where TDbContext : DbContext
    {
        _syncStateTracker = serviceProvider.GetService<GameDataSyncStateTracker>();
        _options = serviceProvider.GetService<GameDataOptions>();

        PropertyInfo[] props = GetType().GetProperties(BindingFlags.Public | BindingFlags.Instance);

        foreach (PropertyInfo prop in props)
        {
            Type propType = prop.PropertyType;
            if (!propType.IsGenericType || propType.GetGenericTypeDefinition() != typeof(IGameDataStore<,>)) continue;
            if (!prop.CanWrite)
            {
                throw new InvalidOperationException(
                    $"GameData store property '{GetType().Name}.{prop.Name}' must have a setter.");
            }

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
            
            string tableName = tableAttr.ResolveTableName(entityType);
            string? expectedSchemaFingerprint = entityType.GetField("SchemaFingerprint",
                BindingFlags.Public | BindingFlags.Static)?.GetValue(null) as string;
        
            Type storeType = typeof(GameDataStore<,>).MakeGenericType(genericArgs);
            // 게임 데이타 record들이 모든 인스턴스화가됨.
            IGameDataLoadable store = (IGameDataLoadable)Activator.CreateInstance(
                storeType, loader, tableName, tableAttr.Schema, expectedSchemaFingerprint)!;
            if (!_loadablesByTableName.TryAdd(tableName, store))
            {
                throw new InvalidOperationException(
                    $"Duplicate GameData table name '{tableName}' registered in {GetType().Name}.");
            }

            prop.SetValue(this, store);
            _gameDataLoadables.Add(store);
        }
    }

    public async Task ReloadAllAsync(CancellationToken cancellationToken = default)
    {
        Dictionary<string, TableSyncState>? dbStates = _syncStateTracker is not null
            ? await _syncStateTracker.FetchCurrentStateAsync(cancellationToken)
            : null;

        ParallelOptions parallelOptions = new()
        {
            MaxDegreeOfParallelism = _options?.MaxLoadConcurrency ?? 8,
            CancellationToken = cancellationToken
        };

        await Parallel.ForEachAsync(_gameDataLoadables, parallelOptions, async (store, ct) =>
        {
            await store.LoadAsync(ct);
            if (dbStates is not null && dbStates.TryGetValue(store.TableName, out TableSyncState? state))
            {
                _syncStateTracker?.SetLoadedState(store.TableName, state);
            }
        });
    }

    public async Task ReloadTableAsync(string tableName, CancellationToken cancellationToken = default)
    {
        if (!_loadablesByTableName.TryGetValue(tableName, out IGameDataLoadable? store))
        {
            throw new KeyNotFoundException($"Game data table '{tableName}' is not registered in {GetType().Name}.");
        }

        Dictionary<string, TableSyncState>? dbStates = _syncStateTracker is not null
            ? await _syncStateTracker.FetchCurrentStateAsync(cancellationToken)
            : null;

        await store.LoadAsync(cancellationToken);

        if (dbStates is not null && dbStates.TryGetValue(store.TableName, out TableSyncState? state))
        {
            _syncStateTracker?.SetLoadedState(store.TableName, state);
        }
    }

    public async Task ReloadTablesAsync(IEnumerable<string> tableNames, CancellationToken cancellationToken = default)
    {
        List<IGameDataLoadable> stores = [];
        foreach (string tableName in tableNames.Distinct(StringComparer.OrdinalIgnoreCase))
        {
            if (!_loadablesByTableName.TryGetValue(tableName, out IGameDataLoadable? store))
            {
                throw new KeyNotFoundException($"Game data table '{tableName}' is not registered in {GetType().Name}.");
            }
            stores.Add(store);
        }

        if (stores.Count == 0) return;

        Dictionary<string, TableSyncState>? dbStates = _syncStateTracker is not null
            ? await _syncStateTracker.FetchCurrentStateAsync(cancellationToken)
            : null;

        ParallelOptions parallelOptions = new()
        {
            MaxDegreeOfParallelism = _options?.MaxLoadConcurrency ?? 8,
            CancellationToken = cancellationToken
        };

        await Parallel.ForEachAsync(stores, parallelOptions, async (store, ct) =>
        {
            await store.LoadAsync(ct);
            if (dbStates is not null && dbStates.TryGetValue(store.TableName, out TableSyncState? state))
            {
                _syncStateTracker?.SetLoadedState(store.TableName, state);
            }
        });
    }
}

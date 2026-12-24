using SyncnetPlatform.GameData.Interfaces;
using System.Collections.Frozen;

namespace SyncnetPlatform.GameData;
internal sealed class GameDataStore<TKey, TEntity>(
    IGameDataLoader<TEntity> gameDataLoader,
    string tableName, 
    string?  schemaName = null,
    string?  expectedSchemaFingerprint = null) 
    : IGameDataStore<TKey, TEntity>, IGameDataLoadable 
    where TKey: notnull 
    where TEntity: class, IGameData<TKey> 
{
    private volatile FrozenDictionary<TKey, TEntity> _cache = FrozenDictionary<TKey, TEntity>.Empty;
    public string Name => typeof(TEntity).Name;
    public string TableName => tableName;
    public string? SchemaName => schemaName;
    public string? ExpectedSchemaFingerprint => expectedSchemaFingerprint;
    
    public async Task LoadAsync(CancellationToken cancellationToken = default)
    {
        IEnumerable<TEntity> items = await gameDataLoader.FetchAllAsync(cancellationToken);
        _cache = items.ToFrozenDictionary(x => x.Id);
    }

    public TEntity Get(TKey id) 
        => _cache.TryGetValue(id, out TEntity? entity)
            ? entity
            : throw new KeyNotFoundException($"GameData '{Name}' with Id '{id}' was not found.");
    public bool TryGet(TKey id, out TEntity entity) 
        => _cache.TryGetValue(id, out entity!);
    public IReadOnlyCollection<TEntity> GetAll() 
        => _cache.Values;
}

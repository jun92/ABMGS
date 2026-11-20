
using System.Collections.Frozen;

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

public interface IGameDataLoader<TEntity>
{
    Task<IEnumerable<TEntity>> FetchAllAsync(string tableName, CancellationToken cancellationToken = default);
    
}

internal interface IGameDataLoadable
{
    string TableName { get; }
    Task LoadAsync(CancellationToken cancellationToken = default);
}

[AttributeUsage(AttributeTargets.Property)]
public sealed class GameDataTableAttribute(string tableName) : Attribute
{
    public string TableName { get; } = tableName;
}

internal sealed class GameDataStore<TKey, TEntity>(
    string tableName, 
    IGameDataLoader<TEntity> GameDataLoader) 
    : IGameDataStore<TKey, TEntity>, IGameDataLoadable where TKey: notnull where TEntity: IGameData<TKey> 
{
    private volatile FrozenDictionary<TKey, TEntity> _cache = FrozenDictionary<TKey, TEntity>.Empty;
    public TEntity Get(TKey id)
    {
        throw new NotImplementedException();
    }

    public bool TryGet(TKey id, out TEntity entity)
    {
        throw new NotImplementedException();
    }


    public IReadOnlyCollection<TEntity> GetAll()
    {
        throw new NotImplementedException();
    }

    public string TableName { get; } = tableName;
    public Task LoadAsync(CancellationToken cancellationToken = default)
    {
        throw new NotImplementedException();
    }
}

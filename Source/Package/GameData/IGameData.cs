using System.Collections;
using System.Diagnostics.CodeAnalysis;

namespace SyncnetPlatform.GameData;

using GameDataRowType = IReadOnlyDictionary<string, object?>;

public interface IGameData
{
    Task Initialize(IGameDataLoader gameDataLoader);
    TDataType GetOneItem<TDataType>(string category, string rowKey, string columnKey);
    GameDataRowType GetRow(string category, string rowKey);
    IReadOnlyList<GameDataRowType> GetRows(string category, string[] rowKeys);
}

public interface IGameDataContainer
{
    IGameDataContainer Register<TData>(string tableName) where TData : class;
    // IGameDataContainer Register<TData, TKey>(string tableName, TData data, Func<TData, TKey> getKey)
    //     where TData : class
    //     where TKey : notnull;
    
    Task LoadAsync(CancellationToken ct = default);
    
    IReadOnlyList<TData> Get<TData>(string tableName) where TData : class;
    bool TryGet<TData>(string tableName, [NotNullWhen(true)] out IReadOnlyList<TData> value) where TData : class;
    
    // TData Get<TData, TKey>(string tableName, TKey key) 
    //     where TData : class
    //     where TKey : notnull;
    //
    // bool TryGet<TData, TKey>(string tableName, TKey key, [NotNullWhen(true)] out TData value)
    //     where TData : class
    //     where TKey : notnull;

}

public abstract class GameDataContainerBase : IGameDataContainer
{
    private readonly Dictionary<string, IList> _storage = new(StringComparer.OrdinalIgnoreCase);
    // private readonly Dictionary<string, object> _indexedStorage = new(StringComparer.OrdinalIgnoreCase);
    public abstract Task LoadAsync(CancellationToken ct = default);
    public abstract IGameDataContainer Register<TData>(string tableName) where TData : class;

    protected void AddOrMerge(string tableName, IList parsedList)
    {
        if (_storage.TryGetValue(tableName, out IList? existingList))
        {
            foreach (IList list in existingList)
            {
                existingList.Add(list);
            }
        }
        else
        {
            _storage[tableName] = parsedList;
        }
    }
    
    // public IGameDataContainer Register<TData, TKey>(string tableName, TData data, Func<TData, TKey> getKey) where TData : class where TKey : notnull
    // {
    // }


    public IReadOnlyList<TData> Get<TData>(string tableName) where TData : class
    {
        throw new NotImplementedException();
    }

    public bool TryGet<TData>(string tableName, out IReadOnlyList<TData> value) where TData : class
    {
        throw new NotImplementedException();
    }

    // public TData Get<TData, TKey>(string tableName, TKey key) where TData : class where TKey : notnull
    // {
    // }
    //
    // public bool TryGet<TData, TKey>(string tableName, TKey key, out TData value) where TData : class where TKey : notnull
    // {
    // }
}

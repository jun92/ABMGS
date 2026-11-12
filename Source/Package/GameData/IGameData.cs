namespace SyncnetPlatform.GameData;

using GameDataRowType = IReadOnlyDictionary<string, object?>;

public interface IGameData
{
    Task Initialize(IGameDataLoader gameDataLoader);
    TDataType GetOneItem<TDataType>(string category, string rowKey, string columnKey);
    GameDataRowType GetRow(string category, string rowKey);
    IReadOnlyList<GameDataRowType> GetRows(string category, string[] rowKeys);
}

public interface IGameDataLoader
{
    Task LoadAsync();
}

namespace SyncnetPlatform.GameData.Interfaces;

public interface IGameData<out TKey> where TKey : notnull
{
    TKey Id { get;  }
}
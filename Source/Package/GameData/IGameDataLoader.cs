namespace SyncnetPlatform.GameData;
public interface IGameDataLoader
{
    Task LoadAsync(string path);
}

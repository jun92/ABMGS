namespace SyncnetPlatform.GameData;
internal interface IGameDataLoadable
{
    string Name { get; }
    Task LoadAsync(CancellationToken cancellationToken = default);
}

namespace SyncnetPlatform.GameData.Interfaces;
internal interface IGameDataLoadable
{
    string Name { get; }
    Task LoadAsync(CancellationToken cancellationToken = default);
}

namespace SyncnetPlatform.GameData.Interfaces;
internal interface IGameDataLoadable
{
    string Name { get; }
    string TableName { get; }
    string? SchemaName { get; }
    string? ExpectedSchemaFingerprint { get; }
    Task LoadAsync(CancellationToken cancellationToken = default);
}

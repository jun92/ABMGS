namespace SyncnetPlatform.GameData;
public sealed class GameDataHotReloadOptions
{
    public bool Enabled { get; set; } = true;
    public bool EnableListenNotify { get; set; } = true;
    public string SchemaName { get; set; } = "game_data";
    public string SyncStateTableName { get; set; } = "__sync_state";
    public string NotifyChannel { get; set; } = "game_data_updated";
    
    public TimeSpan FallbackPollingInterval { get; set; } = TimeSpan.FromSeconds(60);
    public TimeSpan ReconnectDelay { get; set; } = TimeSpan.FromSeconds(5);
    public int MaxReloadJitterMs { get; set; } = 3000;
    public bool StrictSchemaFingerprintCheck { get; set; } = true;

}

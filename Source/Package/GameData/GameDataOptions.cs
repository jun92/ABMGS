namespace SyncnetPlatform.GameData;

public sealed class GameDataOptions
{
    public bool LoadOnStartup { get; set; } = false;
    public bool IgnoreMissingTables { get; set; } = true;
    public string SchemaName { get; set; } = "game_data";
    public string SyncStateTableName { get; set; } = "__sync_state";
    public int MaxLoadConcurrency { get; set; } = 8;

    public HotReloadOptions HotReload { get; } = new();

    internal void Validate()
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(SchemaName);
        ArgumentException.ThrowIfNullOrWhiteSpace(SyncStateTableName);
        ArgumentOutOfRangeException.ThrowIfLessThan(MaxLoadConcurrency, 1);

        if (HotReload.Enabled)
        {
            ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(HotReload.FallbackPollingInterval, TimeSpan.Zero);
            ArgumentOutOfRangeException.ThrowIfLessThan(HotReload.ReconnectDelay, TimeSpan.Zero);
            ArgumentOutOfRangeException.ThrowIfNegative(HotReload.MaxReloadJitterMs);
        }
    }

    public sealed class HotReloadOptions
    {
        public bool Enabled { get; set; } = false;
        public bool EnableListenNotify { get; set; } = true;
        public string NotifyChannel { get; set; } = "game_data_updated";
        public TimeSpan FallbackPollingInterval { get; set; } = TimeSpan.FromSeconds(60);
        public TimeSpan ReconnectDelay { get; set; } = TimeSpan.FromSeconds(5);
        public int MaxReloadJitterMs { get; set; } = 3000;
        public bool StrictSchemaFingerprintCheck { get; set; } = true;
    }
}

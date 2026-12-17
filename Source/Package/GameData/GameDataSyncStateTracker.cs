using System.Collections.Concurrent;
using System.Text.RegularExpressions;
using Microsoft.Extensions.Logging;
using Npgsql;

namespace SyncnetPlatform.GameData;

internal sealed record TableSyncState(long Version, string SchemaFingerprint, string ContentHash);

internal sealed partial class GameDataSyncStateTracker(
    GameDataHotReloadOptions options,
    ILogger<GameDataSyncStateTracker> logger, 
    NpgsqlDataSource? dataSource = null)
{
    private readonly ConcurrentDictionary<string, TableSyncState> _loadedState = new();
    
}

using System.Collections.Concurrent;
using System.Text.RegularExpressions;
using Microsoft.Extensions.Logging;
using Npgsql;

namespace SyncnetPlatform.GameData;

internal sealed record TableSyncState(long Version, string SchemaFingerprint, string ContentHash);

internal sealed partial class GameDataSyncStateTracker(
    GameDataOptions options,
    ILogger<GameDataSyncStateTracker> logger, 
    NpgsqlDataSource? dataSource = null)
{
    private readonly ConcurrentDictionary<string, TableSyncState> _loadedState = new(StringComparer.OrdinalIgnoreCase);
    private readonly string _schemaName = SanitizeIdentifier(options.SchemaName);
    private readonly string _syncStateTableName = SanitizeIdentifier(options.SyncStateTableName);
    private readonly string _selectSql = $"""
                                          SELECT "table_name", "version", "schema_fingerprint", "content_hash"
                                          FROM "{SanitizeIdentifier(options.SchemaName)}"."{SanitizeIdentifier(options.SyncStateTableName)}";
                                          """;
    
    public bool TryGetLoadedState(string tableName, out TableSyncState state) => _loadedState.TryGetValue(tableName, out state!);
    public void SetLoadedState(string tableName, TableSyncState state) => _loadedState[tableName] = state;
    public void RemoveLoadedState(string tableName) => _loadedState.TryRemove(tableName, out _);

    public async Task CaptureBaseLineAsync(CancellationToken ct = default)
    {
        var states = await FetchCurrentStateAsync(ct);
        if (states is null) return;
        foreach (var (tableName, state) in states)
        {
            _loadedState[tableName] = state;
        }
    }

    internal async Task<Dictionary<string, TableSyncState>?> FetchCurrentStateAsync(CancellationToken ct = default)
    {
        if (dataSource is null) return null;
        try
        {
            await using NpgsqlConnection conn = await dataSource.OpenConnectionAsync(ct);
            await using NpgsqlCommand cmd = new(_selectSql, conn);
            await using NpgsqlDataReader reader = await cmd.ExecuteReaderAsync(ct);
            
            var result = new Dictionary<string, TableSyncState>(StringComparer.OrdinalIgnoreCase);
            while (await reader.ReadAsync(ct))
            {
                result[reader.GetString(0)] = new TableSyncState(
                    reader.GetInt64(1),
                    reader.IsDBNull(2) ? string.Empty : reader.GetString(2),
                    reader.IsDBNull(3) ? string.Empty : reader.GetString(3));
            }
            return result;
        }
        catch (PostgresException ex) when (ex.SqlState == PostgresErrorCodes.UndefinedTable)
        {
            LogSyncStateTableMissing(_schemaName, _syncStateTableName);
            return null;
        }
    }

    internal static string SanitizeIdentifier(string raw)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(raw);
        string cleaned = InvalidIdentifierRegex().Replace(raw.Trim().ToLowerInvariant(), "_");
        return string.IsNullOrEmpty(cleaned) || char.IsDigit(cleaned[0]) ? "_" + cleaned : cleaned;
    }
    
    [GeneratedRegex(@"[^a-z0-9_]")]
    private static partial Regex InvalidIdentifierRegex();
    
    [LoggerMessage(LogLevel.Debug, "Sync state table '{Schema}.{Table}' does not exist yet. Skipping state read.")]
    partial void LogSyncStateTableMissing(string schema, string table);
}

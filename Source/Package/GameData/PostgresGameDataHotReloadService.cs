using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Npgsql;
using SyncnetPlatform.GameData.Interfaces;

namespace SyncnetPlatform.GameData;

internal partial class PostgresGameDataHotReloadService(
    GameDataContext context,
    GameDataSyncStateTracker tracker,
    GameDataHotReloadOptions options,
    ILogger<PostgresGameDataHotReloadService> logger, 
    NpgsqlDataSource? dataSource = null) : BackgroundService
{
    private readonly SemaphoreSlim _reloadLock = new(1, 1);


    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!options.Enabled)
        {
            LogHotReloadDisabled();
            return;
        }

        if (dataSource is null)
        {
            LogDataSourceMissing();
            return;
        }

        if (!options.EnableListenNotify || string.IsNullOrWhiteSpace(options.NotifyChannel))
        {
            await RunPollingOnlyLoopAsync(stoppingToken);
            return;
        }

        await RunListenWithFallbackLoopAsync(stoppingToken);
    }

    private async Task RunListenWithFallbackLoopAsync(CancellationToken stoppingToken)
    {
        string channel = GameDataSyncStateTracker.SanitizeIdentifier(options.NotifyChannel);

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await using NpgsqlConnection listenConnection = await dataSource!.OpenConnectionAsync(stoppingToken);
                bool notificationReceived = false;
                string? lastPayload = null;

                listenConnection.Notification += (_, args) =>
                {
                    notificationReceived = true;
                    lastPayload = args.Payload;
                };

                await using (NpgsqlCommand listenCmd = new($"LISTEN \"{channel}\";", listenConnection))
                {
                    await listenCmd.ExecuteNonQueryAsync(stoppingToken);
                }

                LogListeningStarted(channel, options.FallbackPollingInterval);

                // Catch up on anything committed during startup or reconnect window
                await CheckAndReloadAsync(applyJitter: false, stoppingToken);

                while (!stoppingToken.IsCancellationRequested)
                {
                    notificationReceived = false;
                    await listenConnection.WaitAsync(options.FallbackPollingInterval, stoppingToken);

                    if (notificationReceived)
                    {
                        LogNotificationReceived(channel, lastPayload ?? string.Empty);
                        await CheckAndReloadAsync(applyJitter: true, stoppingToken);
                    }
                    else
                    {
                        await CheckAndReloadAsync(applyJitter: false, stoppingToken);
                    }
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                LogListenConnectionError(ex, options.ReconnectDelay);
                try
                {
                    await Task.Delay(options.ReconnectDelay, stoppingToken);
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    break;
                }
            }
        }
    }

    private async Task RunPollingOnlyLoopAsync(CancellationToken stoppingToken)
    {
        LogPollingModeStarted(options.FallbackPollingInterval);
        using PeriodicTimer timer = new(options.FallbackPollingInterval);
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                await CheckAndReloadAsync(applyJitter: false, stoppingToken);

            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                LogPollingError(ex);
            }
        }

    }
    private async Task CheckAndReloadAsync(bool applyJitter, CancellationToken ct)
    {
        await _reloadLock.WaitAsync(ct);
        try
        {
            Dictionary<string, TableSyncState>? dbStates = await tracker.FetchCurrentStateAsync(ct);
            if (dbStates is null || dbStates.Count == 0) return;

            List<(IGameDataLoadable store, TableSyncState TargetState)> toReload = [];

            foreach (var (tableName, dbState) in dbStates)
            {
                if (!context.LoadablesByTableName.TryGetValue(tableName, out IGameDataLoadable? store))
                {
                    continue;
                }

                if (tracker.TryGetLoadedState(tableName, out TableSyncState loaded) &&
                    string.Equals(loaded.ContentHash, dbState.ContentHash, StringComparison.Ordinal))
                {
                    continue;
                }

                if (options.StrictSchemaFingerprintCheck &&
                    !string.IsNullOrWhiteSpace(store.ExpectedSchemaFingerprint) &&
                    !string.Equals(store.ExpectedSchemaFingerprint, dbState.SchemaFingerprint,
                        StringComparison.Ordinal))
                {
                    LogSchemaFingerprintMismatch(tableName, store.ExpectedSchemaFingerprint, dbState.SchemaFingerprint);
                    continue;
                }

                toReload.Add((store, dbState));
            }

            if (toReload.Count == 0) return;
            if (applyJitter && options.MaxReloadJitterMs > 0)
            {
                int jitterMs = Random.Shared.Next(0, options.MaxReloadJitterMs);
                await Task.Delay(options.MaxReloadJitterMs * jitterMs, ct);
            }

            foreach (var (store, targetState) in toReload)
            {
                try
                {
                    await store.LoadAsync(ct);
                    tracker.SetLoadedState(store.TableName, targetState);
                    LogTableHotReloaded(store.TableName, targetState.Version);
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    LogTableHotReloadFailed(ex, store.TableName, targetState.Version);
                }
            }
        }
        finally
        {
            _reloadLock.Release();
        }

    }
    [LoggerMessage(LogLevel.Information, "GameData hot reload is disabled")]
    partial void LogHotReloadDisabled();
    [LoggerMessage(LogLevel.Warning, "NpgsqlDataSource is not registered. Skipping PostgreSQL GameData hot reload")]
    partial void LogDataSourceMissing();
    [LoggerMessage(LogLevel.Information, "Listening for GameData updates on channel '{Channel}' (fallback poll: {Interval})")]
    partial void LogListeningStarted(string channel, TimeSpan interval);
    [LoggerMessage(LogLevel.Information, "Polling for GameData updates every {Interval} (LISTEN/NOTIFY disabled)")]
    partial void LogPollingModeStarted(TimeSpan interval);
    [LoggerMessage(LogLevel.Information, "Received GameData update notification on '{Channel}': {Payload}")]
    partial void LogNotificationReceived(string channel, string payload);
    [LoggerMessage(LogLevel.Warning, "GameData LISTEN connection interrupted. Reconnecting in {Delay}...")]
    partial void LogListenConnectionError(Exception ex, TimeSpan delay);
    [LoggerMessage(LogLevel.Warning, "Failed to poll GameData sync state.")]
    partial void LogPollingError(Exception ex);
    [LoggerMessage(LogLevel.Error, "Schema fingerprint mismatch for table '{Table}'. Expected '{Expected}', DB has '{Actual}'. Skipping hot reload; server redeployment is required")]
    partial void LogSchemaFingerprintMismatch(string table, string expected, string actual);
    [LoggerMessage(LogLevel.Information, "Hot-reloaded GameData table '{Table}' to version {Version}")]
    partial void LogTableHotReloaded(string table, long version);
    [LoggerMessage(LogLevel.Error, "Failed to hot-reload GameData table '{Table}' (version {Version}). Retaining previous cache")]
    partial void LogTableHotReloadFailed(Exception ex, string table, long version);
}

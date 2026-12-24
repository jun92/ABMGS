using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Npgsql;

namespace SyncnetPlatform.GameData;
internal sealed partial class GameDataDbContextInitializer(
    GameDataContext context,
    GameDataSyncStateTracker syncStateTracker,
    GameDataOptions options,
    ILogger<GameDataDbContextInitializer> logger) : IHostedService
{
    public async Task StartAsync(CancellationToken cancellationToken)
    {
        if (!options.LoadOnStartup)
        {
            LogStartupLoadingDisabled();
            return;
        }

        // Capture __sync_state baseline BEFORE loading so changes committed during startup are caught by hot reload
        await syncStateTracker.CaptureBaseLineAsync(cancellationToken);
        
        LogLoadingCountGameDataTables(context.GameDataLoadables.Count);
        ParallelOptions parallelOptions = new()
        {
            MaxDegreeOfParallelism = options.MaxLoadConcurrency,
            CancellationToken = cancellationToken
        };

        await Parallel.ForEachAsync(context.GameDataLoadables, parallelOptions, async (store, ct) =>
        {
            try
            {
                await store.LoadAsync(ct);
                LogLoadedGameDataName(store.Name);
            }
            catch (PostgresException ex) when (options.IgnoreMissingTables && ex.SqlState == PostgresErrorCodes.UndefinedTable)
            {
                syncStateTracker.RemoveLoadedState(store.TableName);
                LogMissingGameDataTableSkipped(store.TableName);
            }
        });
        LogAllGameDataTableLoadedSuccessfully();
    }
    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    [LoggerMessage(LogLevel.Information, "GameData startup loading is disabled")]
    partial void LogStartupLoadingDisabled();

    [LoggerMessage(LogLevel.Information, "Loading {Count} game data tables..")]
    partial void LogLoadingCountGameDataTables(int count);

    [LoggerMessage(LogLevel.Information, "Loaded game data: {Name}")]
    partial void LogLoadedGameDataName(string name);

    [LoggerMessage(LogLevel.Warning, "Game data table '{TableName}' does not exist yet. Skipping initial load.")]
    partial void LogMissingGameDataTableSkipped(string tableName);

    [LoggerMessage(LogLevel.Information, "All game data table loaded successfully")]
    partial void LogAllGameDataTableLoadedSuccessfully();
}

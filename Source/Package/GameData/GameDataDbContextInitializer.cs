using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace SyncnetPlatform.GameData;
internal sealed partial class GameDataDbContextInitializer(
    GameDataContext context,
    GameDataSyncStateTracker syncStateTracker,
    ILogger<GameDataDbContextInitializer> logger) : IHostedService
{
    public async Task StartAsync(CancellationToken cancellationToken)
    {
        // Capture __sync_state baseline BEFORE loading so changes committed during startup are caught by hot reload
        await syncStateTracker.CaptureBaseLineAsync(cancellationToken);
        
        LogLoadingCountGameDataTables(context.GameDataLoadables.Count);
        IEnumerable<Task> tasks = context.GameDataLoadables
            .Select(async store =>
            {
                await store.LoadAsync(cancellationToken);
                LogLoadedGameDataName(store.Name);
            });
        await Task.WhenAll(tasks);
        LogAllGameDataTableLoadedSuccessfully();

    }
    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
    [LoggerMessage(LogLevel.Information, "Loading {Count} game data tables..")]
    partial void LogLoadingCountGameDataTables(int count);

    [LoggerMessage(LogLevel.Information, "Loaded game data: {Name}")]
    partial void LogLoadedGameDataName(string name);

    [LoggerMessage(LogLevel.Information, "All game data table loaded successfully")]
    partial void LogAllGameDataTableLoadedSuccessfully();
}

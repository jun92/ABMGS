using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using SyncnetPlatform.Actors;
using SyncnetPlatform.Databases;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace SyncnetPlatform.Repositories;

public class RdbPlayerModelRepository(
    IDbContextFactory<SyncnetDbContext> dbContextFactory,
    ILogger<RdbPlayerModelRepository> logger)
    : IPlayerModelRepository
{
    private readonly ILogger<RdbPlayerModelRepository> _logger = logger;

    public async Task<PlayerState> GetOrCreate(Guid playerId, string playerName = "")
    {
        await using SyncnetDbContext dbContext = await dbContextFactory.CreateDbContextAsync();
        PlayerData? playerData = await dbContext.Players.Where(w => w.PlayerId == playerId).FirstOrDefaultAsync();
        if (playerData == null) 
        {
            playerData = new PlayerData
            {
                PlayerId = playerId,
                PlayerName = playerName
            };
            await dbContext.Players.AddAsync(playerData);
            await dbContext.SaveChangesAsync();
        }

        var state = new PlayerState
        {
            Id = playerData.Id,
            PlayerId = playerData.PlayerId,
            PlayerName = playerData.PlayerName
        };
        IReadOnlyList<string> indexerPropertyNames = PlayerModelMetadataCache.GetIndexerPropertyNames(dbContext);
        foreach (string key in indexerPropertyNames)
        {
            state[key] = playerData[key];
        }
        return state;
    }

    public async Task<PlayerState> Update(PlayerState playerState)
    {
        await using SyncnetDbContext dbContext = await dbContextFactory.CreateDbContextAsync();

        var playerData = await dbContext.Players.FindAsync(playerState.Id);
        if(playerData == null)
        {
            throw new KeyNotFoundException(nameof(playerState));
        }

        playerData.PlayerName = playerState.PlayerName;
        IReadOnlyList<string> indexerPropertyNames = PlayerModelMetadataCache.GetIndexerPropertyNames(dbContext);

        foreach (string key in indexerPropertyNames)
        {
            playerData[key] = playerState[key];
        }

        dbContext.Players.Update(playerData);
        await dbContext.SaveChangesAsync();
        return playerState;
    }
}
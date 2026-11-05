using SyncnetPlatform.Actors;

namespace SyncnetPlatform.Repositories;
public interface IPlayerModelRepository
{
    Task<PlayerState> GetOrCreate(Guid playerId, string playerName = "");
    Task<PlayerState> Update(PlayerState playerData);
}

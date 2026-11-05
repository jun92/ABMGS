using SyncnetPlatform.Actors;
using SyncnetPlatform.Network.Buffers;

namespace SyncnetPlatform.Interfaces.Actors;

//public record PlayerActionResult(Dictionary<Guid, byte[]> PlayerUpdatedStats);

//public record PatchPlayerExtendDataRequest(Guid PlayerId, string PatchRequestType, byte[] PatchData);
// public record PlayerActionResult(PatchPlayerExtendDataRequest[] PatchPlayerExtendDataRequests);

public record PlayRoomActionResult(byte[] PlayRoomUpdatedState);

[GenerateSerializer] public record PlayerExtendDataPatch(Guid PlayerId, byte[] PatchSet);
[GenerateSerializer] public record PlayerExtendDataPatches(List<PlayerExtendDataPatch> PlayerExtendDataPatchSets);


public interface IPlayRoomCustomEventHandler
{
    Task<IPlayRoomCustomState> OnPlayRoomInitializingAsync();
    
    Task OnPlayRoomDestroyingAsync();

    Task<int> AddPlayerToPlayRoom(Guid id, byte[] playerExtendData);

    /// <summary>
    /// Process custom actions upon player's request.
    /// </summary>
    /// <param name="playerId"></param>
    /// <param name="actionType"></param>
    /// <param name="actionParameter"></param>
    /// <param name="sendBuffer"></param>
    /// <returns>
    /// PlayerActionResult: if not null, player extend data will be updated with this and database too.
    /// PlayRoomActionResult: if not null, play room's states are serialized and broadcast to all players in the playroom.
    /// </returns>
    Task<(PlayerExtendDataPatches?, PlayRoomActionResult?)> ReqPlayerActionToPlayRoom(Guid playerId, string actionType, byte[] actionParameter, IPlayRoomSendBuffer sendBuffer);
    Task OnTimer(float delta);
}

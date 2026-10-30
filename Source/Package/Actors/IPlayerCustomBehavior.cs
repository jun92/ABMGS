
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace SyncnetPlatform.Actors;

public interface IPlayerCustomBehavior
{
    Task<bool> OnLoginAsync(PlayerState playerData, CancellationToken? cancellationToken = null);
    Task<bool> OnLogoutAsync(CancellationToken? cancellationToken = null);

    // Simple request from game client for doing some task on the backend side.
    void UpdatePlayerExtendDataByUserAction(string actionType, byte[] actionParameters, PlayerState playerState);
    
    // As a result of play room's game end result.
    bool UpdatePlayerExtendDataByPlayRoomResult(string playRoomResultType, byte[] updatedData, PlayerState playerState);
    bool PatchPlayerExtendData(byte[] patchData, PlayerState playerState);

    void OnCreatePlayRoom(PlayerState playerState, Guid playRoomId, byte[]? roomState);
    void OnJoinPlayRoom(PlayerState playerState, Guid playRoomId, bool isOwner, byte[]? roomState);
    
    void OnLeavePlayRoom(PlayerState playerState, Guid playRoomId);
    
    byte[] Serialize(IReadOnlyDictionary<string, object?> playerState);
    
    IPlayerDataExtend GetPlayerCustomState();
}

public interface IPlayerDataExtend
{
    void Initialize(IReadOnlyDictionary<string, object?> state);
    byte[] Serialize(IReadOnlyDictionary<string, object?> playerState);
    Dictionary<string, object?> ToDictionary(byte[] data);
    Dictionary<string, object?> ToDictionary();
}



using Microsoft.Extensions.Logging;
using SyncnetPlatform.Actors;
using SyncnetPlatform.Interfaces.Actors;
using SyncnetPlatform.Protocols.Generated;

namespace SyncnetPlatform.Actors.Components;

public partial class PlayRoomSession(
    ILogger<PlayRoomSession> logger, 
    IGrainFactory grainFactory, 
    Guid playerId, 
    PlayerState playerState)
{
    private readonly List<Guid> _joinedRoomList = [];
    private IPlayerCustomBehavior? _playerCustomBehavior = null;


    public void SetPlayerCustomBehavior(IPlayerCustomBehavior? playerCustomBehavior)
    {
        _playerCustomBehavior = playerCustomBehavior;
    }


    public async Task<(PacketErrorCodes, byte[]?)> CreatePlayRoom(Guid newPlayRoomId, string roomName, bool isPrivate, int maxCapacity, string roomPassword)
    {
        #region Early exit check
        if(_joinedRoomList.Contains(newPlayRoomId)) return (PacketErrorCodes.AlreadyInRoom, []);
        #endregion 
        
        IPlayRoomActor newPlayRoomActor = grainFactory.GetGrain<IPlayRoomActor>(newPlayRoomId);

        PacketErrorCodes errorCode = PacketErrorCodes.Success;
        byte[]? serializedPlayRoomState = null;

        (errorCode, serializedPlayRoomState) = await newPlayRoomActor.Create(
            roomName, 
            isPrivate, 
            maxCapacity, 
            roomPassword, 
            BuildPlayerRoomMember(newPlayRoomId));

        if (errorCode == PacketErrorCodes.Success)
        {
            _joinedRoomList.Add(newPlayRoomId);
        }
        
        LogNewRoomCreated(newPlayRoomId.ToString(), playerId.ToString());
        return (errorCode, serializedPlayRoomState);
    }
    
    public async Task<(PacketErrorCodes, byte[])> JoinPlayRoom(Guid roomId)
    {
        #region Early exit check
        if (_joinedRoomList.Contains(roomId)) return (PacketErrorCodes.AlreadyInRoom, []);
        #endregion
        
        PacketErrorCodes errorCode = PacketErrorCodes.Success;
        IPlayRoomActor playRoomActor = grainFactory.GetGrain<IPlayRoomActor>(roomId);

        (errorCode, byte[] playRoomCustomState) = await playRoomActor.JoinPlayer(BuildPlayerRoomMember(roomId));
        if (errorCode == PacketErrorCodes.Success)
        {
            _joinedRoomList.Add(roomId);
        }
        return (errorCode, playRoomCustomState);
    }

    public async Task<PacketErrorCodes> PlayerActionToPlayRoom(Guid roomId, string actionType, byte[] actionParameters)
    {
        if (!_joinedRoomList.Contains(roomId)) return PacketErrorCodes.YoureNotInTheRoom;
        
        IPlayRoomActor playRoomActor = grainFactory.GetGrain<IPlayRoomActor>(roomId);
        return await playRoomActor.ReqPlayerActionToPlayRoom(playerId, actionType, actionParameters);
    }
    
    
    public async Task<List<PlayRoomMember>> GetPlayerListInPlayRoom(Guid roomId)
    {
        IPlayRoomActor playRoomActor = grainFactory.GetGrain<IPlayRoomActor>(roomId);
        List<PlayRoomMember> players = await playRoomActor.GetPlayersInPlayRoom();
        return players;
    }

    public async Task<PacketErrorCodes> LeavePlayRoom(Guid roomId)
    {
        IPlayRoomActor playRoomActor = grainFactory.GetGrain<IPlayRoomActor>(roomId);
        PacketErrorCodes result = await playRoomActor.LeavePlayer(BuildPlayerRoomMember(roomId));
        _joinedRoomList.Remove(roomId);

        return result;
    }

    public bool IsAlreadyInRoom(Guid roomId) => _joinedRoomList.Contains(roomId);


    private PlayRoomMember BuildPlayerRoomMember(Guid roomId)
        => new PlayRoomMember(roomId, playerId, playerState.PlayerName, 
            _playerCustomBehavior == null ? [] : _playerCustomBehavior.Serialize(playerState.Extension));

    [LoggerMessage(LogLevel.Information, "new room[{RoomId}] created by Player[{PlayerId}]")]
    partial void LogNewRoomCreated(string roomId, string playerId);
}


using Microsoft.EntityFrameworkCore.Diagnostics;
using SyncnetPlatform.Extensions;
using SyncnetPlatform.Interfaces.Actors;
using SyncnetPlatform.Network.Attributes;
using SyncnetPlatform.Network.Utils;
using SyncnetPlatform.PacketBuilder;
using SyncnetPlatform.Protocols.Generated;
using SendableType = byte[];

namespace SyncnetPlatform.Actors;
public partial class PlayerActor
{
    [PacketHandler(typeof(ReqCreateRoom))]
    public async Task HandleReqCreateRoom(ReqCreateRoom request)
    {
        if (!IsActiveActor()) return;
        if (!IsPlayRoomInitialized()) return;
        
        PacketErrorCodes errorCode = PacketErrorCodes.Success;
        byte[]? serializedPlayRoomState = null;
        Guid newPlayRoomId = Guid.NewGuid();
        ResCreateRoomArgs resCreateRoomArgs;
        SendableType dataToSend;
        
        (errorCode, serializedPlayRoomState) = await _playRoomSession.CreatePlayRoom(
            newPlayRoomId, request.Name, request.Private, request.MaxCount, request.Password);
        if (errorCode != PacketErrorCodes.Success)
        {
            resCreateRoomArgs = new ResCreateRoomArgs(errorCode, newPlayRoomId, []);
            dataToSend =  SyncnetPacketBuilder.Build(resCreateRoomArgs);
            await _sendQueueActor.Push(dataToSend);
            return; 
        }
        
        // delegating onCreatePlayRoom event.
        playerCustomBehavior?.OnCreatePlayRoom(_playerState, newPlayRoomId, serializedPlayRoomState);
        
        resCreateRoomArgs = new ResCreateRoomArgs(errorCode, newPlayRoomId, serializedPlayRoomState);
        dataToSend = SyncnetPacketBuilder.Build(resCreateRoomArgs);
        await _sendQueueActor.Push(dataToSend);
    }

    [PacketHandler(typeof(ReqJoinRoom))]
    public async Task HandleReqJoinRoom(ReqJoinRoom request)
    {
        if (!IsActiveActor()) return;
        if (!IsPlayRoomInitialized()) return;
        
        Guid roomId = request.RoomId.ToGuid();
        
        PacketErrorCodes errorCode = PacketErrorCodes.Success;
        (errorCode, byte[] playRoomCustomState) = await _playRoomSession.JoinPlayRoom(roomId);
        
        playerCustomBehavior?.OnJoinPlayRoom(_playerState, roomId, false, playRoomCustomState);

        ResJoinRoomArgs resJoinRoomArgs = new(errorCode, 0, playRoomCustomState);
        SendableType dataToSend = SyncnetPacketBuilder.Build(resJoinRoomArgs);
        await _sendQueueActor.Push(dataToSend);
    }

    [PacketHandler(typeof(ReqPlayerListInRoom))]
    public async Task HandleReqPlayerListInRoom(ReqPlayerListInRoom request)
    {
        if (!IsActiveActor()) return;
        if (!IsPlayRoomInitialized()) return;

        Guid roomId = request.RoomId.ToGuid();
        List<PlayRoomMember> players = await _playRoomSession!.GetPlayerListInPlayRoom(roomId);
        ResPlayerListInRoomArgs resPlayerListInRoomArgs = new(
            roomId,
            [.. players.Select(s => 
                new PlayerInfoInRoomArgs(
                    s.PlayerId, 
                    s.PlayerName, 
                    s.PlayerExtendData ??[]
                    )
            )]);
        SendableType dataToSend = SyncnetPacketBuilder.Build(resPlayerListInRoomArgs);

        await _sendQueueActor.Push(dataToSend);
    }

    [PacketHandler(typeof(ReqLeaveRoom))]
    public async Task HandleReqLeavePlayRoom(ReqLeaveRoom request)
    {
        if (!IsActiveActor()) return;
        if (!IsPlayRoomInitialized()) return;
        
        Guid roomId = request.RoomId.ToGuid();
        PacketErrorCodes result = await _playRoomSession!.LeavePlayRoom(roomId);

        if (result == PacketErrorCodes.Success)
        {
            playerCustomBehavior?.OnLeavePlayRoom(_playerState, roomId);
        }

        ResLeaveRoomArgs resLeaveRoomArgs = new(result);
        SendableType dataToSend = SyncnetPacketBuilder.Build(resLeaveRoomArgs);
        await _sendQueueActor.Push(dataToSend);
    }
    
    [PacketHandler(typeof(ReqPlayerActionToPlayRoom))]
    public async Task HandleReqPlayerActionToPlayRoom(ReqPlayerActionToPlayRoom request)
    {
        if (!IsActiveActor()) return;
        if (!IsPlayRoomInitialized()) return;

        Guid roomId = request.RoomId.ToGuid();

        PacketErrorCodes errorCode = await _playRoomSession.PlayerActionToPlayRoom(roomId, request.ActionType,
            request.GetActionParameterArray());
        
        ResPlayerActionToPlayRoomArgs resPlayerActionToPlayRoomArgs = new(errorCode, 0);
        SendableType packetToSendBack = SyncnetPacketBuilder.Build(resPlayerActionToPlayRoomArgs);
        await _sendQueueActor!.Push(packetToSendBack);
    }
}

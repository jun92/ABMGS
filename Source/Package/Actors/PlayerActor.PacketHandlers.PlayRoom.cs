using SyncnetPlatform.Extensions;
using SyncnetPlatform.Interfaces.Actors;
using SyncnetPlatform.Network.Attributes;
using SyncnetPlatform.Network.Utils;
using SyncnetPlatform.Protocols.Generated;
using BinaryArrayType = byte[];

namespace SyncnetPlatform.Actors;
public partial class PlayerActor
{
    [PacketHandler(typeof(ReqCreateRoom))]
    public async Task HandleReqCreateRoom(ReqCreateRoom request)
    {
        if (!_isOnline || _playRoomSession is null || _sendQueueActor is null) return;
        
        PacketErrorCodes errorCode = PacketErrorCodes.Success;
        byte[]? serializedPlayRoomState = null;
        Guid newPlayRoomId = Guid.NewGuid();
        ResCreateRoomArgs resCreateRoomArgs;
        BinaryArrayType dataToSend;
        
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
        if (!_isOnline || _playRoomSession is null) return;
        
        Guid roomId = request.RoomId.ToGuid();
        
        PacketErrorCodes errorCode = PacketErrorCodes.Success;
        (errorCode, byte[] playRoomCustomState) = await _playRoomSession.JoinPlayRoom(roomId);
        
        playerCustomBehavior?.OnJoinPlayRoom(_playerState, roomId, false, playRoomCustomState);

        await _sendQueueActor!.Push(SyncnetPacketBuilder.Build<ResJoinRoomArgs>(
            new ResJoinRoomArgs(
                errorCode, 
                0, 
                playRoomCustomState)
            )
            );
    }

    [PacketHandler(typeof(ReqPlayerListInRoom))]
    public async Task HandleReqPlayerListInRoom(ReqPlayerListInRoom request)
    {
        if (!_isOnline || _playRoomSession is null) return;

        Guid roomId = request.RoomId.ToGuid();
        List<PlayRoomMember> players = await _playRoomSession!.GetPlayerListInPlayRoom(roomId);

        await _sendQueueActor!.Push(SyncnetPacketBuilder.Build<ResPlayerListInRoomArgs>(
            new ResPlayerListInRoomArgs(
                roomId, 
                [.. players.Select(s => new PlayerInfoInRoomArgs(s.PlayerId, s.PlayerName, s.PlayerExtendData ??
                    []))]
               )));
    }

    [PacketHandler(typeof(ReqLeaveRoom))]
    public async Task HandleReqLeavePlayRoom(ReqLeaveRoom request)
    {
        if (!_isOnline || _playRoomSession is null || _sendQueueActor is null) return;
        
        Guid roomId = request.RoomId.ToGuid();
        PacketErrorCodes result = await _playRoomSession!.LeavePlayRoom(roomId);

        if (result == PacketErrorCodes.Success)
        {
            playerCustomBehavior?.OnLeavePlayRoom(_playerState, roomId);
        }

        await _sendQueueActor.Push(SyncnetPacketBuilder.Build<ResLeaveRoomArgs>(
            new ResLeaveRoomArgs(result)
            ));
    }
    
    [PacketHandler(typeof(ReqPlayerActionToPlayRoom))]
    public async Task HandleReqPlayerActionToPlayRoom(ReqPlayerActionToPlayRoom request)
    {
        if (!_isOnline || _playRoomSession is null) return;

        Guid roomId = request.RoomId.ToGuid();

        PacketErrorCodes errorCode = await _playRoomSession!.PlayerActionToPlayRoom(roomId, PlayerId, request.ActionType,
            request.GetActionParameterArray());
        ResPlayerActionToPlayRoomArgs resPlayerActionToPlayRoomArgs = new(errorCode, 0);
        byte[] packetToSendBack = SyncnetPacketBuilder.Build(resPlayerActionToPlayRoomArgs);
        await _sendQueueActor!.Push(packetToSendBack);
    }
}

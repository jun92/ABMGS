using SyncnetPlatform.Extensions;
using SyncnetPlatform.Network.Attributes;
using SyncnetPlatform.Network.Utils;
using SyncnetPlatform.PacketBuilder;
using SyncnetPlatform.Protocols.Generated;

namespace SyncnetPlatform.Actors;

public partial class PlayerActor
{
    [PacketHandler(typeof(Ping))]
    public async Task HandlePing(Ping request)
    {
        if (!IsActiveActor()) return;
        
        PongArgs pongArgs = new(request.Seq + 1);
        byte[] packetToSendBack = SyncnetPacketBuilder.Build(pongArgs);
        await _sendQueueActor.Push(packetToSendBack);
    }

    [PacketHandler(typeof(ReqUserInfo))]
    public async Task HandleReqUserInfo(ReqUserInfo request)
    {
        if (!IsActiveActor()) return;
        
        byte[] serializedPlayerExtendData = playerCustomBehavior != null ? playerCustomBehavior.Serialize(_playerState.Extension) : [];
        ResUserInfoArgs resUserInfoArgs = new(PlayerId, _playerState.PlayerName, serializedPlayerExtendData);
        byte[] packetToSendBack = SyncnetPacketBuilder.Build(resUserInfoArgs);
        await _sendQueueActor.Push(packetToSendBack);
    }

    [PacketHandler(typeof(ReqUpdatePlayerName))]
    public async Task HandleReqUpdatePlayerName(ReqUpdatePlayerName request)
    {
        if (!IsActiveActor()) return;
        
        _playerState.PlayerName = request.PlayerName;
        _isDirtyPlayerData = true;
        ResUpdatePlayerNameArgs resUpdatePlayerNameArgs = new(PacketErrorCodes.Success);
        byte[] packetToSendBack = SyncnetPacketBuilder.Build(resUpdatePlayerNameArgs);
        await _sendQueueActor.Push(packetToSendBack);
    }
    
    [PacketHandler(typeof(ReqUserActionForUpdatePlayerExtendData))]
    public async Task HandleReqUserActionForUpdatePlayerCustomData(ReqUserActionForUpdatePlayerExtendData request)
    {
        if (!IsActiveActor()) return;
        
        if(playerCustomBehavior is not null)
        {
            playerCustomBehavior.UpdatePlayerExtendDataByUserAction(
                request.ActionType,
                request.GetActionParameterArray(),
                _playerState
                );
            _isDirtyPlayerData = true;
            await _sendQueueActor.Push(
                SyncnetPacketBuilder.Build<ResUserActionForUpdatePlayerExtendDataArgs>(
                    new ResUserActionForUpdatePlayerExtendDataArgs(
                        PacketErrorCodes.Success,
                        nameof(PacketErrorCodes.Success),
                        playerCustomBehavior != null ? playerCustomBehavior.Serialize(_playerState.Extension) : []
                        //SerializePlayerExtendData()
                        )));
        }
        else
        {
            await _sendQueueActor.Push(
                SyncnetPacketBuilder.Build<ResUserActionForUpdatePlayerExtendDataArgs>(
                    new ResUserActionForUpdatePlayerExtendDataArgs(
                        PacketErrorCodes.InterfaceNotImplemented,
                        nameof(PacketErrorCodes.InterfaceNotImplemented),
                        []
                        )));
        }
    }

    [PacketHandler(typeof(ReqDirectDeliveryData))]
    public async Task HandleReqDirectDeliveryData(ReqDirectDeliveryData request)
    {
        if (!IsActiveActor()) return;
        
        Guid toPlayerId = request.ToPlayerId.ToGuid();
        PacketErrorCodes result = await SendDirectDeliverData(
            toPlayerId,
            request.Data, 
            request.DataType);
        await _sendQueueActor.Push(SyncnetPacketBuilder.Build<ResDirectDeliveryDataArgs>(new ResDirectDeliveryDataArgs(result)));
    }
}

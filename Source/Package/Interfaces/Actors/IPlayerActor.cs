using Orleans;
using Orleans.Concurrency;
using SyncnetPlatform.Actors;
using SyncnetPlatform.Controllers;
using SyncnetPlatform.Protocols.Generated;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Threading.Tasks;

namespace SyncnetPlatform.Interfaces.Actors;

[Alias("SyncnetPlatform.Interfaces.Actors.IPlayerActor")]
internal interface IPlayerActor : IGrainWithGuidKey, IPacketHandlerActor
{
    /// <summary>
    /// Custom message directed delivery
    /// </summary>
    /// <param name="fromPlayerId">who sent this</param>
    /// <param name="message">message</param>
    /// <param name="dataType">invite/whisper</param>
    /// <returns>ErrorCode defined in ErrorCodes.fbs file</returns>
    [Alias("OnDirectDeliveryData")]
    Task<PacketErrorCodes> OnDirectDeliveryData(Guid fromPlayerId, string message, DirectDeliveryDataType dataType);
    
    /// <summary>
    /// when members in a playroom has been changed if you're in a playroom.
    /// </summary>
    /// <param name="playRoomMember">The target</param>
    /// <param name="memberStatus">what's happened</param>
    /// <returns></returns>
    [Alias("OnUpdateForPlayRoomMembers")]
    ValueTask OnUpdateForPlayRoomMembers(PlayRoomMember playRoomMember, PlayRoomMemberUpdateReason memberStatus);
    
    [Alias("SendDirectDeliverData")]
    Task<PacketErrorCodes> SendDirectDeliverData(Guid toPlayerId, string message, DirectDeliveryDataType dataType);
     
    [Alias("SetOnline")]
    ValueTask SetOnline(bool isOnline);

    [Alias("OnUpdatePlayRoomCustomState")]
    ValueTask OnUpdatePlayRoomCustomState(Guid roomId, byte[] customState);

    [Alias("OnPlayerActionToPlayRoomResult")]
    ValueTask OnPlayerActionToPlayRoomResult(Guid roomId, string resultType, byte[] resultParameters);
        
    [AlwaysInterleave]
    [Alias("OnPatchPlayerExtendData")]
    ValueTask OnPatchPlayerExtendData(byte[] patchData);
}



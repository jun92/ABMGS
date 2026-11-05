using SyncnetPlatform.Interfaces.Actors;
using SyncnetPlatform.Protocols.Generated;

namespace SyncnetPlatform.Actors.Components;
// public interface IPlayRoomSession
// {
//     Task<(PacketErrorCodes, byte[]?)> CreatePlayRoom(Guid newPlayRoomId, string roomName, bool isPrivate, int maxCapacity, string roomPassword);
//     Task<(PacketErrorCodes, byte[])> JoinPlayRoom(Guid roomId);
//     Task<List<PlayRoomMember>> GetPlayerListInPlayRoom(Guid roomId);
//     Task<PacketErrorCodes> LeavePlayRoom(Guid roomId);
//     bool IsAlreadyInRoom(Guid roomId);
//     Task<PacketErrorCodes> PlayerActionToPlayRoom(Guid roomId, Guid playerId, string actionType, byte[] actionParameters);
//     void SetPlayerCustomBehavior(IPlayerCustomBehavior? playerCustomBehavior);
// }

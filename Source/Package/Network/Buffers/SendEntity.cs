using SyncnetPlatform.Actors;

namespace SyncnetPlatform.Network.Buffers;
public record SendEntity(string PacketType, byte[] Data,  Func<PlayRoomMember, bool> FilterFunc);

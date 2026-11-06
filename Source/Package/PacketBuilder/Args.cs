using SyncnetPlatform.Network.Utils;
using SyncnetPlatform.Protocols.Generated;

namespace SyncnetPlatform.PacketBuilder;


// Player.fbs
[GenerateSerializer] public record PingArgs(int Seq) : IPacketBuildArgs;
[GenerateSerializer] public record PongArgs(int Seq) : IPacketBuildArgs;
[GenerateSerializer] public record ReqUserInfoArgs(): IPacketBuildArgs;
[GenerateSerializer] public record ResUserInfoArgs(Guid PlayerId, string PlayerName, byte[] PlayerExtendData): IPacketBuildArgs;
[GenerateSerializer] public record ReqUpdatePlayerNameArgs(string PlayerName) : IPacketBuildArgs;
[GenerateSerializer] public record ResUpdatePlayerNameArgs(PacketErrorCodes Result): IPacketBuildArgs;

[GenerateSerializer] public record ReqUserActionForUpdatePlayerExtendDataArgs(string ActionType, byte[] ActionParameters) : IPacketBuildArgs;
[GenerateSerializer] public record ResUserActionForUpdatePlayerExtendDataArgs(PacketErrorCodes Result, string Message, byte[] UpdatedPlayerExtendData) : IPacketBuildArgs;

[GenerateSerializer] public record ReqDirectDeliveryDataArgs(Guid ToPlayerId, string Message, DirectDeliveryDataType DateType) : IPacketBuildArgs;
[GenerateSerializer] public record ResDirectDeliveryDataArgs(PacketErrorCodes ErrorCode) : IPacketBuildArgs;
[GenerateSerializer] public record OnDirectDeliveryDataArgs(Guid FromPlayerId, string Message, DirectDeliveryDataType DataType) : IPacketBuildArgs;

[GenerateSerializer] public record ReqCreateRoomArgs(string Name, bool IsPrivate = true, string Password = "", int MaxCount = 1, byte[]? PlayerMetadata = null) : IPacketBuildArgs;
[GenerateSerializer] public record ResCreateRoomArgs(PacketErrorCodes Result, Guid RoomId, byte[]? RoomState = null) : IPacketBuildArgs;

[GenerateSerializer] public record ReqJoinRoomArgs(Guid RoomId, string Password) : IPacketBuildArgs;
[GenerateSerializer] public record ResJoinRoomArgs(PacketErrorCodes Result, int AppErrorCode, byte[]? RoomState = null): IPacketBuildArgs;
[GenerateSerializer] public record OnPlayerJoinRoomArgs(Guid RoomId, Guid PlayerId, string PlayerName, byte[]? PlayerMetadata): IPacketBuildArgs;

[GenerateSerializer] public record ReqPlayerListInRoomArgs(Guid RoomId) : IPacketBuildArgs;
[GenerateSerializer] public record ResPlayerListInRoomArgs(Guid RoomId, PlayerInfoInRoomArgs[] PlayerInfo) : IPacketBuildArgs;
[GenerateSerializer] public record PlayerInfoInRoomArgs(Guid PlayerId, string PlayerName, byte[] PlayerExtendData);

[GenerateSerializer] public record OnPlayRoomStateUpdateArgs(Guid RoomId, byte[] UpdatedPlayRoomState) : IPacketBuildArgs;

[GenerateSerializer] public record ReqPlayerActionToPlayRoomArgs(Guid RoomId, string ActionType, byte[] ActionParameter) : IPacketBuildArgs;
[GenerateSerializer] public record ResPlayerActionToPlayRoomArgs(PacketErrorCodes Result, int AppErrorCode) : IPacketBuildArgs;
[GenerateSerializer] public record OnPlayerActionToPlayRoomResultArgs(string ActionType, byte[] ActionParameterResult) : IPacketBuildArgs;
[GenerateSerializer] public record ReqLeaveRoomArgs(Guid RoomId) : IPacketBuildArgs;
[GenerateSerializer] public record ResLeaveRoomArgs(PacketErrorCodes Result) : IPacketBuildArgs;
[GenerateSerializer] public record OnPlayerLeaveRoomArgs(Guid RoomId, Guid PlayerId, string PlayerName): IPacketBuildArgs;

[GenerateSerializer] public record OnPlayerExtendDataPatchedArgs(byte[] PatchedPlayerData) : IPacketBuildArgs;




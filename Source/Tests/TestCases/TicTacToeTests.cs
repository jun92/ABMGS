using Silo.Player;
using SyncnetPlatform.Extensions;
using SyncnetPlatform.Network.Utils;
using SyncnetPlatform.Protocols.Generated;
using System.Net.WebSockets;
using TGame.Packets;

namespace SyncnetPlatform.Tests;

public partial class ABMGS_TestMain
{
    private async Task<Guid> CreatePlayRoom(ClientWebSocket creator)
    {
        var (result, packetWrapper) = await SendAndReceive(creator, BuildReqCreatePlayRoomPacket("TestRoom", false, "", 2, null));
        Assert.NotEqual(0, result.Count);
        Assert.Equal(SystemPacket.ResCreateRoom, packetWrapper.SystemPacketType);
        ResCreateRoom resCreateRoom = packetWrapper.SystemPacketAsResCreateRoom();
        Assert.Equal(PacketErrorCodes.Success, resCreateRoom.Result);
        Guid roomId = resCreateRoom.RoomId.ToGuid();
        Assert.NotEqual(Guid.Empty, roomId);
        byte[] customRoomState = resCreateRoom.GetRoomStateArray();
        TttGamePlayRoomState  tttGamePlayRoomState = new TttGamePlayRoomState();
        tttGamePlayRoomState.Deserialize(customRoomState);
        Assert.Empty(tttGamePlayRoomState.PlayerReadyState);
        return roomId;
    }

    private async Task JoinPlayRoom(ClientWebSocket joiner, Guid roomId)
    {
        var (result, packetWrapper) = await SendAndReceive(joiner, BuildReqJoinPlayRoomPacket(roomId));
        Assert.NotEqual(0, result.Count);
        Assert.Equal(SystemPacket.ResJoinRoom, packetWrapper.SystemPacketType);
        ResJoinRoom resJoinRoom = packetWrapper.SystemPacketAsResJoinRoom();
        Assert.Equal(PacketErrorCodes.Success, resJoinRoom.Result);
    }
    
    private async Task CannotJoinPlayRoom(ClientWebSocket failer, Guid roomId)
    {
        var (result, packetWrapper) = await SendAndReceive(failer, BuildReqJoinPlayRoomPacket(roomId));
        Assert.NotEqual(0, result.Count);
        Assert.Equal(SystemPacket.ResJoinRoom, packetWrapper.SystemPacketType);
        ResJoinRoom resJoinRoom = packetWrapper.SystemPacketAsResJoinRoom();
        Assert.Equal(PacketErrorCodes.RoomFull, resJoinRoom.Result);
    }
    
    [Fact]
    public async Task TicTacToeGamePlayTest()
    {
        var player01 = await CreateAuthoredWebSocket();
        var player02 = await CreateAuthoredWebSocket();
        var playerCannotJoin = await CreateAuthoredWebSocket();

        WebSocketReceiveResult result;
        PacketWrapper packetWrapper;
        
        // Get Player's Guids
        Guid player1Id = await GetPlayerIdAndAssert(player01);
        Guid player2Id = await GetPlayerIdAndAssert(player02);

        // Player01 creates a play room.
        Guid roomId = await CreatePlayRoom(player01);
        // player02 joins the play room.
        await JoinPlayRoom(player02, roomId);
        // Player3 can't join
        await CannotJoinPlayRoom(playerCannotJoin, roomId);

        // player01 gets the nofitication of player02 in.
        (result, packetWrapper) = await ReceiveAsync(player01);
        Assert.NotEqual(0, result.Count);
        Assert.Equal(SystemPacket.OnPlayerJoinRoom, packetWrapper.SystemPacketType);
        OnPlayerJoinRoom onPlayerJoinRoom = packetWrapper.SystemPacketAsOnPlayerJoinRoom();

        
        // Player1 sends ready packet and receive the delta information of play room state's
        byte[] setReadyParameters01 = BuildTGameReqActionSetReady(player1Id, true);
        byte[] reqPlayerActionToPlayRoom01 = BuildReqPlayerActionToPlayRoom(roomId, Command.Ready, setReadyParameters01);
        
        (result, packetWrapper) = await SendAndReceive(player01, reqPlayerActionToPlayRoom01);
        Assert.NotEqual(0, result.Count);
        Assert.Equal(SystemPacket.OnPlayerActionToPlayRoomResult, packetWrapper.SystemPacketType);
        OnPlayerActionToPlayRoomResult onPlayerActionToPlayRoomResult01 =
            packetWrapper.SystemPacketAsOnPlayerActionToPlayRoomResult();
        Assert.Equal("update-ready-state", onPlayerActionToPlayRoomResult01.ActionType);
        TGameReqActionSetReady gameReqActionSetReady01 = TttGamePacketSerializer.DeserializeGameReqActionSetReady(onPlayerActionToPlayRoomResult01
            .GetActionParameterResultArray());
        Assert.Equal(player1Id.ToString(), gameReqActionSetReady01.PlayerId);
        Assert.True(gameReqActionSetReady01.ReadyState);

        // result of player-action-to-play-room itself.
        (result, packetWrapper) = await ReceiveAsync(player01);
        Assert.NotEqual(0, result.Count);
        Assert.Equal(SystemPacket.ResPlayerActionToPlayRoom, packetWrapper.SystemPacketType);
        Assert.Equal(PacketErrorCodes.Success, packetWrapper.SystemPacketAsResPlayerActionToPlayRoom().Result);

        // other(player02) should receive the updated delta information of the play room custom state
        (result, packetWrapper) = await ReceiveAsync(player02);
        Assert.NotEqual(0, result.Count);
        Assert.Equal(SystemPacket.OnPlayerActionToPlayRoomResult, packetWrapper.SystemPacketType);
        OnPlayerActionToPlayRoomResult onPlayerActionToPlayRoomResult02 =
            packetWrapper.SystemPacketAsOnPlayerActionToPlayRoomResult();
        Assert.Equal("update-ready-state", onPlayerActionToPlayRoomResult01.ActionType);
        TGameReqActionSetReady gameReqActionSetReady02 = TttGamePacketSerializer.DeserializeGameReqActionSetReady(onPlayerActionToPlayRoomResult02
            .GetActionParameterResultArray());
        Assert.Equal(player1Id.ToString(), gameReqActionSetReady02.PlayerId);
        Assert.True(gameReqActionSetReady02.ReadyState);
        
        
        

        // Flushing remaining received the result of ResPlayerActionToPlayerRoom
        // (result, packetWrapper) = await ReceiveAsync(player01);
        // Assert.NotEqual(0, result.Count);
        // Assert.Equal(SystemPacket.ResPlayerActionToPlayRoom, packetWrapper.SystemPacketType);
        // Assert.Equal(PacketErrorCodes.Success, packetWrapper.SystemPacketAsResPlayerActionToPlayRoom().Result);
        // TttGamePlayRoomState playRoomState = new TttGamePlayRoomState();
        // playRoomState.Deserialize(serailizedPlayRoomState);
        
        // Assert.True(playRoomState.PlayerReadyState.TryGetValue(player1Id, out bool isPlayerReady));
        // Assert.True(isPlayerReady);
        //
        // Assert.True(playRoomState.PlayerReadyState.TryGetValue(player2Id, out isPlayerReady));
        // Assert.False(isPlayerReady);

        // check the same playroom states are delivered to player02.
        // (result, packetWrapper) = await ReceiveAsync(player02);
        // Assert.NotEqual(0, result.Count);
        // Assert.Equal(SystemPacket.OnPlayRoomStateUpdate, packetWrapper.SystemPacketType);
        // OnPlayRoomStateUpdate onPlayerRoomStateUpdate02 = packetWrapper.SystemPacketAsOnPlayRoomStateUpdate();
        
        // playRoomState.Deserialize(onPlayerRoomStateUpdate02.GetUpdatedRoomStateArray());
        // Assert.True(playRoomState.PlayerReadyState.TryGetValue(player1Id, out  isPlayerReady));
        // Assert.True(isPlayerReady);
        
        // player02 sends ready packet as well.
        // byte[] setReadyParameters02 = BuildTGameReqActionSetReady(player2Id, true);
        // byte[] reqPlayerActionToPlayRoom02 = BuildReqPlayerActionToPlayRoom(roomId, Command.Ready, setReadyParameters02);
        // (result, packetWrapper) = await SendAndReceive(player02, reqPlayerActionToPlayRoom02);
        // Assert.NotEqual(0, result.Count);
        // Assert.Equal(SystemPacket.OnPlayRoomStateUpdate, packetWrapper.SystemPacketType);
        // OnPlayRoomStateUpdate onPlayRoomStateUpdate02 = packetWrapper.SystemPacketAsOnPlayRoomStateUpdate();
        // serailizedPlayRoomState = onPlayRoomStateUpdate02.GetUpdatedRoomStateArray();
        // playRoomState.Deserialize(serailizedPlayRoomState);
        
        // Flushing remaining received the result of ResPlayerActionToPlayerRoom
        // (result, packetWrapper) = await ReceiveAsync(player02);
        // Assert.NotEqual(0, result.Count);
        // Assert.Equal(SystemPacket.OnPlayerActionToPlayRoomResult, packetWrapper.SystemPacketType);
        //Assert.Equal(PacketErrorCodes.Success, packetWrapper.SystemPacketAsOnPlayerActionToPlayRoomResult().ActionParameterResult);
        
        // Assert.True(playRoomState.PlayerReadyState.TryGetValue(player1Id, out isPlayerReady));
        // Assert.True(isPlayerReady);
        //
        // Assert.True(playRoomState.PlayerReadyState.TryGetValue(player2Id, out isPlayerReady));
        // Assert.True(isPlayerReady);
        //
        // (result, packetWrapper) = await ReceiveAsync(player02);
        // Assert.NotEqual(0, result.Count);
        // Assert.Equal(SystemPacket.ResPlayerActionToPlayRoom, packetWrapper.SystemPacketType);
        
        // Player1 should get the room state updates created by player2
        // (result, packetWrapper) = await ReceiveAsync(player01);
        // Assert.NotEqual(0, result.Count);
        // Assert.Equal(SystemPacket.OnPlayRoomStateUpdate, packetWrapper.SystemPacketType);
        // onPlayRoomStateUpdate01 = packetWrapper.SystemPacketAsOnPlayRoomStateUpdate();
        // playRoomState.Deserialize(onPlayRoomStateUpdate01.GetUpdatedRoomStateArray());
        //
        // Assert.True(playRoomState.PlayerReadyState.TryGetValue(player1Id, out isPlayerReady));
        // Assert.True(isPlayerReady);
        //
        // Assert.True(playRoomState.PlayerReadyState.TryGetValue(player2Id, out isPlayerReady));
        // Assert.True(isPlayerReady);
        //
        // await PutMarkerOnBoardTest(roomId, player01, player1Id, player02, player2Id, 0, 0, playRoomState);
        // await PutMarkerOnBoardTest(roomId, player02, player2Id, player01, player1Id, 1, 0, playRoomState);
        // await PutMarkerOnBoardTest(roomId, player01, player1Id, player02, player2Id, 1, 1, playRoomState);
        // await PutMarkerOnBoardTest(roomId, player02, player2Id, player01, player1Id, 2, 0, playRoomState);
        // await PutMarkerOnBoardTest(roomId, player01, player1Id, player02, player2Id, 2, 2, playRoomState);
        
        await CloseAuthoredWebSocket(player01);
        await CloseAuthoredWebSocket(player02);
        await CloseAuthoredWebSocket(playerCannotJoin);

    }
    
    private async Task<Guid> GetPlayerIdAndAssert(ClientWebSocket client)
    {
        var (result, packetWrapper) = await SendAndReceive(client, BuildReqUserInfoPacket());
        Assert.NotEqual(0, result.Count);
        Assert.Equal(SystemPacket.ResUserInfo, packetWrapper.SystemPacketType);
        ResUserInfo playerInfo = packetWrapper.SystemPacketAsResUserInfo();
        Guid playerId = playerInfo.Id.ToGuid();
        Assert.NotEqual(Guid.Empty, playerId);
        return playerId;
    }

    private async Task PutMarkerOnBoardTest(
        Guid roomId, 
        ClientWebSocket playerWhoPuts, 
        Guid playerWhoPutsId, 
        ClientWebSocket playerOpponent,
        Guid playerOpponentId,
        int x, int y, TttGamePlayRoomState tttGamePlayRoomState)
    {
        byte[] reqActionPutMarker = BuildTGameReqActionPutMarker(playerWhoPutsId, x, y);
        
        byte[] reqPlayerActionToPlayRoom = BuildReqPlayerActionToPlayRoom(roomId, Command.PutMarker, reqActionPutMarker );
        (WebSocketReceiveResult result, PacketWrapper packetWrapper) = await SendAndReceive(playerWhoPuts, reqPlayerActionToPlayRoom);
        Assert.NotEqual(0, result.Count);
        
        Assert.Equal(SystemPacket.OnPlayRoomStateUpdate, packetWrapper.SystemPacketType);
        OnPlayRoomStateUpdate onPlayRoomStateUpdate = packetWrapper.SystemPacketAsOnPlayRoomStateUpdate();
        tttGamePlayRoomState.Deserialize(onPlayRoomStateUpdate.GetUpdatedRoomStateArray());
        Assert.Equal(tttGamePlayRoomState.BoardState[x, y].PlayerId, playerWhoPutsId);
        
        (result, packetWrapper) = await ReceiveAsync(playerWhoPuts);
        Assert.NotEqual(0, result.Count);
        Assert.Equal(SystemPacket.ResPlayerActionToPlayRoom, packetWrapper.SystemPacketType);
        ResPlayerActionToPlayRoom resPlayerActionToPlayRoom = packetWrapper.SystemPacketAsResPlayerActionToPlayRoom();
        Assert.Equal(PacketErrorCodes.Success, resPlayerActionToPlayRoom.Result);
        
        (result, packetWrapper) = await ReceiveAsync(playerOpponent);
        Assert.NotEqual(0, result.Count);
        Assert.Equal(SystemPacket.OnPlayRoomStateUpdate, packetWrapper.SystemPacketType);
        onPlayRoomStateUpdate = packetWrapper.SystemPacketAsOnPlayRoomStateUpdate();
        tttGamePlayRoomState.Deserialize(onPlayRoomStateUpdate.GetUpdatedRoomStateArray());
        Assert.Equal(tttGamePlayRoomState.BoardState[x, y].PlayerId, playerWhoPutsId);
    }
}

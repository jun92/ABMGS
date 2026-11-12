using Google.FlatBuffers;
using Silo.Player;
using Silo.TttGame.Models;
using SyncnetPlatform.Extensions;
using SyncnetPlatform.Protocols.Generated;
using System.Net.WebSockets;
using TGame.Packets;
using Xunit.Abstractions;

namespace SyncnetPlatform.Tests.TestCases;

[Collection("AspireCollection")]
public class TicTacToeTests(AspireAppFixture fixture, ITestOutputHelper output):TestBase(fixture, output)
{
    private async Task<Guid> CreatePlayRoom(ClientWebSocket creator)
    {
        (WebSocketReceiveResult result, PacketWrapper packetWrapper) = await SendAndReceive(creator, BuildReqCreatePlayRoomPacket("TestRoom", false, "", 2, null));
        Assert.NotEqual(0, result.Count);
        Assert.Equal(SystemPacket.ResCreateRoom, packetWrapper.SystemPacketType);
        ResCreateRoom resCreateRoom = packetWrapper.SystemPacketAsResCreateRoom();
        Assert.Equal(PacketErrorCodes.Success, resCreateRoom.Result);
        Guid roomId = resCreateRoom.RoomId.ToGuid();
        Assert.NotEqual(Guid.Empty, roomId);
        byte[] customRoomState = resCreateRoom.GetRoomStateArray();
        TttGamePlayRoomState  tttGamePlayRoomState = new TttGamePlayRoomState();
        tttGamePlayRoomState.Deserialize(customRoomState);
        Assert.Single(tttGamePlayRoomState.PlayerReadyState);
        return roomId;
    }

    private async Task JoinPlayRoom(ClientWebSocket joiner, Guid roomId)
    {
        (WebSocketReceiveResult result, PacketWrapper packetWrapper) = await SendAndReceive(joiner, BuildReqJoinPlayRoomPacket(roomId));
        Assert.NotEqual(0, result.Count);
        Assert.Equal(SystemPacket.ResJoinRoom, packetWrapper.SystemPacketType);
        ResJoinRoom resJoinRoom = packetWrapper.SystemPacketAsResJoinRoom();
        Assert.Equal(PacketErrorCodes.Success, resJoinRoom.Result);
    }
    
    private async Task CannotJoinPlayRoom(ClientWebSocket failer, Guid roomId)
    {
        (WebSocketReceiveResult result, PacketWrapper packetWrapper) = await SendAndReceive(failer, BuildReqJoinPlayRoomPacket(roomId));
        Assert.NotEqual(0, result.Count);
        Assert.Equal(SystemPacket.ResJoinRoom, packetWrapper.SystemPacketType);
        ResJoinRoom resJoinRoom = packetWrapper.SystemPacketAsResJoinRoom();
        Assert.Equal(PacketErrorCodes.RoomFull, resJoinRoom.Result);
    }

    private async Task SendReadyAndCheck(Guid RoomId, ClientWebSocket sender, Guid senderId, ClientWebSocket receiver, bool shouldGameStart = false)
    {
        WebSocketReceiveResult result;
        PacketWrapper packetWrapper;
        byte[] setReadyParameters = BuildTGameReqActionSetReady(senderId, true);
        byte[] reqPlayerActionToPlayRoom = BuildReqPlayerActionToPlayRoom(RoomId, Command.Ready, setReadyParameters);
        
        // Player1 sends ready packet and receive the delta information of play room state's
        (result, packetWrapper) = await SendAndReceive(sender, reqPlayerActionToPlayRoom);
        Assert.NotEqual(0, result.Count);
        Assert.Equal(SystemPacket.OnPlayerActionToPlayRoomResult, packetWrapper.SystemPacketType);
        OnPlayerActionToPlayRoomResult onPlayerActionToPlayRoomResult =
            packetWrapper.SystemPacketAsOnPlayerActionToPlayRoomResult();
        Assert.Equal(Command.ReadyUpdated, onPlayerActionToPlayRoomResult.ActionType);
        TGameReqActionSetReady gameReqActionSetReady = TttGamePacketSerializer.DeserializeGameReqActionSetReady(onPlayerActionToPlayRoomResult
            .GetActionParameterResultArray());
        Assert.Equal(senderId.ToString(), gameReqActionSetReady.PlayerId);
        Assert.True(gameReqActionSetReady.ReadyState);

        if (shouldGameStart)
        {
            (result, packetWrapper) = await ReceiveAsync(sender);
            Assert.NotEqual(0, result.Count);
            Assert.Equal(SystemPacket.OnPlayerActionToPlayRoomResult, packetWrapper.SystemPacketType);
            OnPlayerActionToPlayRoomResult onPlayerActionToPlayRoomResult01 =  packetWrapper.SystemPacketAsOnPlayerActionToPlayRoomResult();
            Assert.Equal(Command.GameStart,  onPlayerActionToPlayRoomResult01.ActionType);

            TGameNotifyGameStarted gameNotifyGameStarted =
                TttGamePacketSerializer.DeserializeNotifyGameStarted(onPlayerActionToPlayRoomResult01
                    .GetActionParameterResultArray());
            Assert.NotEqual(string.Empty, gameNotifyGameStarted.StartPlayerId);
        }
        
        // result of player-action-to-play-room itself.
        (result, packetWrapper) = await ReceiveAsync(sender);
        Assert.NotEqual(0, result.Count);
        Assert.Equal(SystemPacket.ResPlayerActionToPlayRoom, packetWrapper.SystemPacketType);
        Assert.Equal(PacketErrorCodes.Success, packetWrapper.SystemPacketAsResPlayerActionToPlayRoom().Result);
        
        // other(player02) should receive the updated delta information of the play room custom state
        (result, packetWrapper) = await ReceiveAsync(receiver);
        Assert.NotEqual(0, result.Count);
        Assert.Equal(SystemPacket.OnPlayerActionToPlayRoomResult, packetWrapper.SystemPacketType);
        OnPlayerActionToPlayRoomResult onPlayerActionToPlayRoomResult02 =
            packetWrapper.SystemPacketAsOnPlayerActionToPlayRoomResult();
        Assert.Equal(Command.ReadyUpdated, onPlayerActionToPlayRoomResult02.ActionType);
        TGameReqActionSetReady gameReqActionSetReady02 = TttGamePacketSerializer.DeserializeGameReqActionSetReady(onPlayerActionToPlayRoomResult02
            .GetActionParameterResultArray());
        Assert.Equal(senderId.ToString(), gameReqActionSetReady02.PlayerId);
        Assert.True(gameReqActionSetReady02.ReadyState);

        if (shouldGameStart)
        {
            (result, packetWrapper) = await ReceiveAsync(receiver);
            Assert.NotEqual(0, result.Count);
            Assert.Equal(SystemPacket.OnPlayerActionToPlayRoomResult, packetWrapper.SystemPacketType);
            OnPlayerActionToPlayRoomResult onPlayerActionToPlayRoomResult03 =  packetWrapper.SystemPacketAsOnPlayerActionToPlayRoomResult();
            Assert.Equal(Command.GameStart,  onPlayerActionToPlayRoomResult03.ActionType);

            TGameNotifyGameStarted gameNotifyGameStarted =
                TttGamePacketSerializer.DeserializeNotifyGameStarted(onPlayerActionToPlayRoomResult03
                    .GetActionParameterResultArray());
            Assert.NotEqual(string.Empty, gameNotifyGameStarted.StartPlayerId);
        }
    }
    
    [Fact]
    public async Task TicTacToeGamePlayTest()
    {
        ClientWebSocket player01 = await CreateAuthoredWebSocket();
        ClientWebSocket player02 = await CreateAuthoredWebSocket();
        ClientWebSocket playerCannotJoin = await CreateAuthoredWebSocket();

        WebSocketReceiveResult result;
        PacketWrapper packetWrapper;
        
        // Get Player's Guids
        (Guid player1Id, int player1WinCount, int player1LoseCount) = await GetPlayerIdAndAssert(player01);
        (Guid player2Id, int player2WinCount, int player2LoseCount) = await GetPlayerIdAndAssert(player02);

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

        // Send ready tests
        await SendReadyAndCheck(roomId, player01, player1Id, player02);
        await SendReadyAndCheck(roomId, player02, player2Id, player01, true);
        
        await PutMarkerOnBoardTest(roomId, player01, player1Id, player02, player2Id, 0, 0);
        await PutMarkerOnBoardTest(roomId, player02, player2Id, player01, player1Id, 1, 0);
        await PutMarkerOnBoardTest(roomId, player01, player1Id, player02, player2Id, 1, 1);
        await PutMarkerOnBoardTest(roomId, player02, player2Id, player01, player1Id, 2, 0);
        await PutMarkerOnBoardTest(roomId, player01, player1Id, player02, player2Id, 2, 2, true, player1Id);
        
        (Guid player1IdAfter, int player1WinCountAfter, int player1LoseCountAfter) = await GetPlayerIdAndAssert(player01);
        (Guid player2IdAfter, int player2WinCountAfter, int player2LoseCountAfter) = await GetPlayerIdAndAssert(player02);
        
        Assert.Equal(player1WinCount + 1, player1WinCountAfter);
        Assert.Equal(player2LoseCount + 1, player2LoseCountAfter);
        
        await CloseAuthoredWebSocket(player01);
        await CloseAuthoredWebSocket(player02);
        await CloseAuthoredWebSocket(playerCannotJoin);

    }
    
    private async Task<(Guid, int, int)> GetPlayerIdAndAssert(ClientWebSocket client)
    {
        var (result, packetWrapper) = await SendAndReceive(client, BuildReqUserInfoPacket());
        Assert.NotEqual(0, result.Count);
        Assert.Equal(SystemPacket.ResUserInfo, packetWrapper.SystemPacketType);
        ResUserInfo playerInfo = packetWrapper.SystemPacketAsResUserInfo();
        Guid playerId = playerInfo.Id.ToGuid();
        Assert.NotEqual(Guid.Empty, playerId);
        TGamePlayerCustomData customData = TGamePlayerCustomData.GetRootAsTGamePlayerCustomData(new ByteBuffer(playerInfo.GetExtendDataArray()));
        return (playerId, customData.WinCount, customData.LoseCount);
    }

    private async Task PutMarkerOnBoardTest(
        Guid roomId, 
        ClientWebSocket playerWhoPuts, 
        Guid playerWhoPutsId, 
        ClientWebSocket playerOpponent,
        Guid playerOpponentId,
        int x, int y,
        bool expectedGameEnd = false,
        Guid expectedWinnerId = default(Guid))
    {
        byte[] reqActionPutMarker = BuildTGameReqActionPutMarker(playerWhoPutsId, x, y);
        byte[] reqPlayerActionToPlayRoom = BuildReqPlayerActionToPlayRoom(roomId, Command.PutMarker, reqActionPutMarker );
        (WebSocketReceiveResult result, PacketWrapper packetWrapper) = await SendAndReceive(playerWhoPuts, reqPlayerActionToPlayRoom);
        Assert.NotEqual(0, result.Count);
        Assert.Equal(SystemPacket.OnPlayerActionToPlayRoomResult, packetWrapper.SystemPacketType);
        OnPlayerActionToPlayRoomResult onPlayerActionToPlayRoomResult01 = packetWrapper.SystemPacketAsOnPlayerActionToPlayRoomResult();
        Assert.Equal(Command.PutMarker, onPlayerActionToPlayRoomResult01.ActionType);
        TGameReqActionPutItem onReqActionPutItem01 =
            TttGamePacketSerializer.DeserializeGameReqActionPutItem(onPlayerActionToPlayRoomResult01
                .GetActionParameterResultArray());
        Assert.Equal(playerWhoPutsId, new Guid(onReqActionPutItem01.PlayerId));
        Assert.Equal(x, onReqActionPutItem01.X);
        Assert.Equal(y, onReqActionPutItem01.Y);
        
        if(expectedGameEnd)
        {
            (result, packetWrapper) = await ReceiveAsync(playerWhoPuts);
            Assert.NotEqual(0, result.Count);
            Assert.Equal(SystemPacket.OnPlayerActionToPlayRoomResult, packetWrapper.SystemPacketType);
            OnPlayerActionToPlayRoomResult onPlayerActionToPlayRoomResultGameEnd01 = packetWrapper.SystemPacketAsOnPlayerActionToPlayRoomResult();
            Assert.Equal(Command.GameEnded, onPlayerActionToPlayRoomResultGameEnd01.ActionType);
            TGameNotifyGameEnd onNotifyGameEnd01 = TttGamePacketSerializer.DeserializeGameNotifyGameEnd(onPlayerActionToPlayRoomResultGameEnd01.GetActionParameterResultArray());
            Assert.Equal(expectedWinnerId, new Guid(onNotifyGameEnd01.Winner));

            (result, packetWrapper) = await ReceiveAsync(playerWhoPuts);
            Assert.NotEqual(0, result.Count);
            Assert.Equal(SystemPacket.OnPlayerExtendDataPatched, packetWrapper.SystemPacketType);
            OnPlayerExtendDataPatched onPatch01 = packetWrapper.SystemPacketAsOnPlayerExtendDataPatched();
            TGamePlayerExtendDataPatchset patchSet01 =
                TGamePlayerExtendDataPatchset.GetRootAsTGamePlayerExtendDataPatchset(
                    new ByteBuffer(onPatch01.GetPatchedPlayerDataArray()));
            Assert.Equal(1, patchSet01.PatchInfoLength);
            Assert.Equal(TttGamePlayerDataExtendDefinition.WinCount, patchSet01.PatchInfo(0)!.Value.IncreaseField);
            Assert.Equal(1, patchSet01.PatchInfo(0)!.Value.IncreaseAmount);
        }

        (result, packetWrapper) = await ReceiveAsync(playerWhoPuts);
        Assert.NotEqual(0, result.Count);
        Assert.Equal(SystemPacket.ResPlayerActionToPlayRoom, packetWrapper.SystemPacketType);
        ResPlayerActionToPlayRoom resPlayerActionToPlayRoom01 = packetWrapper.SystemPacketAsResPlayerActionToPlayRoom();
        Assert.Equal(PacketErrorCodes.Success, resPlayerActionToPlayRoom01.Result);

        (result, packetWrapper) = await ReceiveAsync(playerOpponent);
        Assert.NotEqual(0, result.Count);
        Assert.Equal(SystemPacket.OnPlayerActionToPlayRoomResult, packetWrapper.SystemPacketType);
        OnPlayerActionToPlayRoomResult onPlayerActionToPlayRoomResult02 = packetWrapper.SystemPacketAsOnPlayerActionToPlayRoomResult();
        Assert.Equal(Command.PutMarker, onPlayerActionToPlayRoomResult02.ActionType);
        TGameReqActionPutItem onReqActionPutItem02 =
            TttGamePacketSerializer.DeserializeGameReqActionPutItem(onPlayerActionToPlayRoomResult02
                .GetActionParameterResultArray());
        Assert.Equal(playerWhoPutsId, new Guid(onReqActionPutItem02.PlayerId));
        Assert.Equal(x, onReqActionPutItem02.X);
        Assert.Equal(y, onReqActionPutItem02.Y);
        if (expectedGameEnd)
        {
            (result, packetWrapper) = await ReceiveAsync(playerOpponent);
            Assert.NotEqual(0, result.Count);
            Assert.Equal(SystemPacket.OnPlayerActionToPlayRoomResult, packetWrapper.SystemPacketType);
            OnPlayerActionToPlayRoomResult onPlayerActionToPlayRoomResultGameEnd02 = packetWrapper.SystemPacketAsOnPlayerActionToPlayRoomResult();
            Assert.Equal(Command.GameEnded, onPlayerActionToPlayRoomResultGameEnd02.ActionType);
            TGameNotifyGameEnd onNotifyGameEnd = TttGamePacketSerializer.DeserializeGameNotifyGameEnd(onPlayerActionToPlayRoomResultGameEnd02.GetActionParameterResultArray());
            Assert.Equal(expectedWinnerId, new Guid(onNotifyGameEnd.Winner));
            
            (result, packetWrapper) = await ReceiveAsync(playerOpponent);
            Assert.NotEqual(0, result.Count);
            Assert.Equal(SystemPacket.OnPlayerExtendDataPatched, packetWrapper.SystemPacketType);
            OnPlayerExtendDataPatched onPatch02 = packetWrapper.SystemPacketAsOnPlayerExtendDataPatched(); 
            TGamePlayerExtendDataPatchset patchSet02 = TGamePlayerExtendDataPatchset.GetRootAsTGamePlayerExtendDataPatchset(
                    new ByteBuffer(onPatch02.GetPatchedPlayerDataArray()));
            Assert.Equal(1, patchSet02.PatchInfoLength);
            Assert.Equal(TttGamePlayerDataExtendDefinition.LoseCount, patchSet02.PatchInfo(0)!.Value.IncreaseField);
            Assert.Equal(1, patchSet02.PatchInfo(0)!.Value.IncreaseAmount);
        }
    }
}


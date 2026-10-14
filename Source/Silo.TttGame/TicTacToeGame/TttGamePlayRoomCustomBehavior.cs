using Google.FlatBuffers;
using Microsoft.Extensions.Logging;
using Silo.TttGame.TicTacToeGame;
using SyncnetPlatform.Actors;
using SyncnetPlatform.Network.Buffers;
using TGame.Packets;

namespace Silo.Player;

public struct Command
{
    public const string Ready = "Ready";
    public const string PutMarker = "Put";
}
public class TttGamePlayRoomCustomBehavior(
    IPlayRoomCustomState playRoomCustomState,
    ILogger<TttGamePlayRoomCustomBehavior> logger
    ) : IPlayRoomCustomEventHandler
{
    private readonly ITttGamePlayRoomState? _tttGamePlayRoomState = playRoomCustomState as ITttGamePlayRoomState;
    public Task<IPlayRoomCustomState> OnPlayRoomInitializingAsync()
    {
        return Task.FromResult(playRoomCustomState);
    }

    public Task OnPlayRoomDestroyingAsync()
    {
        return Task.CompletedTask;
    }
    public Task<int> AddPlayerToPlayRoom(Guid id, byte[] playerExtendDataArray)
    {
        if (playerExtendDataArray.Length == 0)
        {
            _tttGamePlayRoomState!.AddPlayer(id, new Dictionary<string, object?>(capacity:0));
            return Task.FromResult(0);
        }
        if (_tttGamePlayRoomState!.CurrentInCount >= 2)
        {
            return Task.FromResult(-1);
        }
        _tttGamePlayRoomState!.AddPlayer(id, TttGamePacketSerializer.DeserializePlayerCustomData(playerExtendDataArray));
        return Task.FromResult(0);
    }
    public Task<(PlayerActionResult?, PlayRoomActionResult?)> ReqPlayerActionToPlayRoom(Guid playerId, string actionType,
        byte[] actionParameter, IPlayRoomSendBuffer sendBuffer)
    {
        switch (actionType)
        {
            case Command.Ready:
                HandleReqPlayerReady(actionParameter, playerId, sendBuffer);
                // play room state has changed. not player state
                return Task.FromResult<(PlayerActionResult?, PlayRoomActionResult?)>((null, new PlayRoomActionResult(_tttGamePlayRoomState!.Serialize())));
            case Command.PutMarker:
                HandleReqPutMarker(actionParameter, playerId, sendBuffer);
                return Task.FromResult<(PlayerActionResult?, PlayRoomActionResult?)>((null, new PlayRoomActionResult(_tttGamePlayRoomState!.Serialize())));
        }
        return Task.FromResult<(PlayerActionResult?, PlayRoomActionResult?)>((null, null));
    }

    private void HandleReqPutMarker(byte[] parameter, Guid playerId, IPlayRoomSendBuffer sendBuffer)
    {
        TGameReqActionPutItem putItem = TGameReqActionPutItem.GetRootAsTGameReqActionPutItem(new ByteBuffer(parameter));
        
        if (!_tttGamePlayRoomState!.PutMarket(putItem.X, putItem.Y, playerId))
        {
            logger.LogError("PutMaker returns Error");
            return;
        }
        if (!_tttGamePlayRoomState!.IsGameOver())
        {
            logger.LogInformation("not game over");
            return;
        }
        
        // if _tttGamePlayRoomState.WinnerPlayerId is Guid.Empty, it's draw, otherwise the winnner is him.

        // byte[] gameEndedPacket = TttGamePacketSerializer.SerializeNotifyGameEnded(_tttGamePlayRoomState.WinnerPlayerId);
        // sendBuffer.BroadcastToAll("gameend", gameEndedPacket);
        
        // Update player data. wincount/losecount/playcount
        // if (_tttGamePlayRoomState.WinnerPlayerId != Guid.Empty)
        // {
        //     
        // }
        
        
    }


    // Flush all delta-ed player custom data to player actors. mostly at the  end of a gameplay.
    private void FlushPlayerCustomDataToPlayerActor()
    {
    }

    private void HandleReqPlayerReady(byte[] parameter, Guid playerId, IPlayRoomSendBuffer sendBuffer)
    {
        // Packet parsing.
        TGameReqActionSetReady readyState = TttGamePacketSerializer.DeserializeGameReqActionSetReady(parameter);
        Guid readyPlayerId = new Guid(readyState.PlayerId);
        // Update play room custom states
        // int result = OnReqPlayerReady(new Guid(readyState.PlayerId), readyState.ReadyState);
        bool isAllReady = _tttGamePlayRoomState!.SetPlayerReady(readyPlayerId, readyState.ReadyState);
        
        
        byte[] dataToBroadcastToPlayRoom = TttGamePacketSerializer.SerializeOnActionSetReady(readyPlayerId, readyState.ReadyState);
        
        sendBuffer.BroadcastToAll("update-ready-state",dataToBroadcastToPlayRoom);

        
        if(isAllReady)
        {
            //all players are ready and good to start a new game.
            // Use your serializer 
            byte[] dataToSend = TttGamePacketSerializer.SerializeNotifyGameStarted(_tttGamePlayRoomState!.GetPlayerIdInTurn());

            List<Guid> players = _tttGamePlayRoomState.GetBroadcastTargets();
            sendBuffer.BroadcastFiltered(players, "gamestart", dataToSend);
        }
        
    }

    public Task OnTimer(float delta)
    {
        return Task.CompletedTask;
    }
}
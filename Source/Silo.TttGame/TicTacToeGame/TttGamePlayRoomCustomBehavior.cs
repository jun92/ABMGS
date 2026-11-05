using Google.FlatBuffers;
using Microsoft.Extensions.Logging;
using Silo.TttGame.Models;
using Silo.TttGame.TicTacToeGame;
using SyncnetPlatform.Actors;
using SyncnetPlatform.Interfaces.Actors;
using SyncnetPlatform.Network.Buffers;
using TGame.Packets;

namespace Silo.Player;

public struct Command
{
    public const string Ready = "Ready";
    public const string ReadyUpdated = "ReadyUpdated";
    public const string GameStart = "GameStart";
    public const string PutMarker = "Put";
    public const string GameEnded = "GameEnded";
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
    public Task<(PlayerExtendDataPatches?, PlayRoomActionResult?)> ReqPlayerActionToPlayRoom(Guid playerId, string actionType,
        byte[] actionParameter, IPlayRoomSendBuffer sendBuffer)
    {
        if (_tttGamePlayRoomState is null) 
            return Task.FromResult<(PlayerExtendDataPatches?, PlayRoomActionResult?)>((null, null));
        
        switch (actionType)
        {
            case Command.Ready:
                HandleReqPlayerReady(actionParameter, playerId, sendBuffer);
                break;
            case Command.PutMarker:
                (bool bSuccess, bool isGameOver) =  HandleReqPutMarker(actionParameter, playerId, sendBuffer);
                if (isGameOver)
                {
                    List<(string, int)> winnerUpdate = [(TttGamePlayerDataExtendDefinition.WinCount, 1)];
                    List<(string, int)> loserUpdate = [(TttGamePlayerDataExtendDefinition.LoseCount, 1)];
                    
                    // _tttGamePlayRoomState!.WinnerPlayerId
                    byte[] winArray = TttGamePacketSerializer.SerializePlayerExtendPatch(winnerUpdate);
                    byte[] loseArray = TttGamePacketSerializer.SerializePlayerExtendPatch(loserUpdate);
                    PlayerExtendDataPatch winnerPatch = new (_tttGamePlayRoomState.WinnerPlayerId, winArray);
                    PlayerExtendDataPatch loserPatch = new (_tttGamePlayRoomState.GetLooserPlayerId(_tttGamePlayRoomState.WinnerPlayerId), loseArray);

                    PlayerExtendDataPatches playerExtendDataPatches = new([winnerPatch, loserPatch]);
                    return  Task.FromResult<(PlayerExtendDataPatches?, PlayRoomActionResult?)>((playerExtendDataPatches, null));

                }
                break;
        }
        return Task.FromResult<(PlayerExtendDataPatches?, PlayRoomActionResult?)>((null, null));
    }

    private (bool, bool) HandleReqPutMarker(byte[] parameter, Guid playerId, IPlayRoomSendBuffer sendBuffer)
    {
        TGameReqActionPutItem putItem = TGameReqActionPutItem.GetRootAsTGameReqActionPutItem(new ByteBuffer(parameter));
        
        if (!_tttGamePlayRoomState!.PutMarket(putItem.X, putItem.Y, playerId))
        {
            logger.LogError("PutMaker returns Error");
            return (false, false);
        }
        
        sendBuffer.PushSendQueue(Command.PutMarker, parameter, p => true);

        if (_tttGamePlayRoomState!.IsGameOver())
        {
            byte[] notifyGameEnded = TttGamePacketSerializer.SerializeNotifyGameEnded(playerId);
            sendBuffer.PushSendQueue(Command.GameEnded, notifyGameEnded, p => true);
            return (true, true);
        }
        return (true, false);
    }

    private void HandleReqPlayerReady(byte[] parameter, Guid playerId, IPlayRoomSendBuffer sendBuffer)
    {
        // Packet parsing.
        TGameReqActionSetReady readyState = TttGamePacketSerializer.DeserializeGameReqActionSetReady(parameter);
        Guid readyPlayerId = new Guid(readyState.PlayerId);

        // Update play room custom states
        bool isAllReady = _tttGamePlayRoomState!.SetPlayerReady(readyPlayerId, readyState.ReadyState);
        
        
        byte[] dataToBroadcastToPlayRoom = TttGamePacketSerializer.SerializeOnActionSetReady(readyPlayerId, readyState.ReadyState);
        sendBuffer.PushSendQueue(Command.ReadyUpdated,dataToBroadcastToPlayRoom, p => true);

        
        if(isAllReady)
        {
            //all players are ready and good to start a new game.
            // Use your serializer 
            byte[] dataToSend = TttGamePacketSerializer.SerializeNotifyGameStarted(_tttGamePlayRoomState!.GetPlayerIdInTurn());

            List<Guid> players = _tttGamePlayRoomState.GetBroadcastTargets();
            sendBuffer.PushSendQueue(Command.GameStart, dataToSend, p => players.Contains(p.PlayerId));

            
        }
        
    }

    public Task OnTimer(float delta)
    {
        return Task.CompletedTask;
    }
}
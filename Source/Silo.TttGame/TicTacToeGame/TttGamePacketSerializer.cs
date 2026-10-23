using Google.FlatBuffers;
using Silo.TttGame.Models;
using TGame.Packets;

namespace Silo.Player;
public class TttGamePacketSerializer
{

    public static TGameReqActionSetReady DeserializeGameReqActionSetReady(byte[] parameter)
    {
        return TGameReqActionSetReady.GetRootAsTGameReqActionSetReady(new ByteBuffer(parameter));
    }

    public static Dictionary<string, object?> DeserializePlayerCustomData(byte[] playerExtendDataArray)
    {
        // FlatBuffer parsing, use your favorite serialize library. ex) protoBuf, json, etc.
        TGamePlayerCustomData playerExtendData = 
            TGamePlayerCustomData.GetRootAsTGamePlayerCustomData(new ByteBuffer(playerExtendDataArray));

        return new Dictionary<string, object?>
        {
            { TttGamePlayerDataExtendDefinition.WinCount, playerExtendData.WinCount },
            { TttGamePlayerDataExtendDefinition.LoseCount, playerExtendData.LoseCount },
            { TttGamePlayerDataExtendDefinition.PlayCount, playerExtendData.PlayCount }
        };
    }

    public static byte[] SerializeNotifyGameStarted(Guid firstPlayerId)
    {
        FlatBufferBuilder builder = new(128);
        StringOffset firstPlayerIdOffset = builder.CreateString(firstPlayerId.ToString());
        Offset<TGameNotifyGameStarted> offset = TGameNotifyGameStarted.CreateTGameNotifyGameStarted(builder, firstPlayerIdOffset);
        builder.Finish(offset.Value);
        return builder.SizedByteArray();
    }

    public static TGameNotifyGameStarted DeserializeNotifyGameStarted(byte[] parameter) => TGameNotifyGameStarted.GetRootAsTGameNotifyGameStarted(new ByteBuffer(parameter));
    

    public static byte[] SerializeNotifyGameEnded(Guid winnerPlayerId)
    {
        FlatBufferBuilder builder = new(128);
        StringOffset winnerPlayerIdOffset = builder.CreateString(winnerPlayerId.ToString());
        Offset<TGameNotifyGameEnd> offset = TGameNotifyGameEnd.CreateTGameNotifyGameEnd(builder, winnerPlayerIdOffset);
        builder.Finish(offset.Value);
        return builder.SizedByteArray();
    }

    public static byte[] SerializeOnActionSetReady(Guid playerId, bool isReady)
    {
        FlatBufferBuilder builder = new(128);
        StringOffset playerIdOffset = builder.CreateString(playerId.ToString());
        TGameOnActionSetReady.StartTGameOnActionSetReady(builder);
        TGameOnActionSetReady.AddPlayerId(builder, playerIdOffset);
        TGameOnActionSetReady.AddReadyState(builder, isReady);
        Offset<TGameOnActionSetReady> offset = TGameOnActionSetReady.EndTGameOnActionSetReady(builder);
        builder.Finish(offset.Value);
        return builder.SizedByteArray();
    }

    public static byte[] SerializeOnReqActionPutItem(Guid playerId, int x, int y)
    {
        FlatBufferBuilder builder = new(128);
        StringOffset playerIdOffset = builder.CreateString(playerId.ToString());
        TGameReqActionPutItem.StartTGameReqActionPutItem(builder);
        TGameReqActionPutItem.AddPlayerId(builder, playerIdOffset);
        TGameReqActionPutItem.AddX(builder, x);
        TGameReqActionPutItem.AddY(builder, y);
        Offset<TGameReqActionPutItem> offset = TGameReqActionPutItem.EndTGameReqActionPutItem(builder);
        builder.Finish(offset.Value);
        return builder.SizedByteArray();
    }
    public static TGameReqActionPutItem DeserializeGameReqActionPutItem(byte[] parameter) => TGameReqActionPutItem.GetRootAsTGameReqActionPutItem(new ByteBuffer(parameter));

    public static byte[] SerializeOnGameEnd(Guid winnerPlayerId)
    {
        FlatBufferBuilder builder = new(64);
        StringOffset winnerPlayerIdOffset = builder.CreateString(winnerPlayerId.ToString());
        TGameNotifyGameEnd.StartTGameNotifyGameEnd(builder);
        TGameNotifyGameEnd.AddWinner(builder, winnerPlayerIdOffset);
        Offset<TGameNotifyGameEnd> offset = TGameNotifyGameEnd.EndTGameNotifyGameEnd(builder);
        builder.Finish(offset.Value);
        return builder.SizedByteArray();
    }
    
    public static TGameNotifyGameEnd DeserializeGameNotifyGameEnd(byte[] parameter) => TGameNotifyGameEnd.GetRootAsTGameNotifyGameEnd(new ByteBuffer(parameter));

    public static byte[] SerializeGameResultUpdate(Guid playerId, string updateField, int increaseValue)
    {
        FlatBufferBuilder builder = new(128);
        StringOffset playerIdOffset = builder.CreateString(playerId.ToString());
        StringOffset updateFieldOffset = builder.CreateString(updateField);
        TGameGameResultUpdate.StartTGameGameResultUpdate(builder);
        TGameGameResultUpdate.AddPlayerId(builder, playerIdOffset);
        TGameGameResultUpdate.AddIncreaseField(builder, updateFieldOffset);
        TGameGameResultUpdate.AddIncreaseAmount(builder, increaseValue);
        Offset<TGameGameResultUpdate> offset = TGameGameResultUpdate.EndTGameGameResultUpdate(builder);
        builder.Finish(offset.Value);
        return builder.SizedByteArray();
    }

}

using Google.FlatBuffers;
using Silo.Player;
using Silo.TestPackets;
using SyncnetPlatform.Actors;
using SyncnetPlatform.Databases;
using SyncnetPlatform.Interfaces.Actors;

public class MyPlayerBehavior : IPlayerCustomBehavior
{
    public Task HandleCustomPacket(byte[] customPacket)
    {
        return Task.CompletedTask;
    }

    public bool UpdatePlayerExtendDataByPlayRoomResult(string playRoomResultType, byte[] updatedData, PlayerState playerState)
    {
        throw new NotImplementedException();
    }

    public bool PatchPlayerExtendData(byte[] patchData, PlayerState playerState)
    {
        throw new NotImplementedException();
    }

    public void OnCreatePlayRoom(PlayerState playerState, Guid playRoomId, byte[]? roomState)
    {
        throw new NotImplementedException();
    }

    public void OnJoinPlayRoom(PlayerState playerState, Guid playRoomId, bool isOwner, byte[]? roomMetaData)
    {
    }

    public void OnLeavePlayRoom(PlayerState playerState, Guid playRoomId)
    {
    }

    public byte[] Serialize(IReadOnlyDictionary<string, object?> playerState)
    {
        return [];
    }

    public IPlayerDataExtend GetPlayerCustomState()
    {
        return new TttGamePlayerExtendData();
    }

    public Task<bool> OnLoginAsync(PlayerState playerData, CancellationToken? cancellationToken = null)
    {
        return Task.FromResult<bool>(false);
    }

    public Task<bool> OnLogoutAsync(CancellationToken? cancellationToken = null)
    {

        return Task.FromResult<bool>(false);
    }

    public Task<byte[]> OverrideCustomDataSerialize(Dictionary<string, object?> playerState, CancellationToken? cancellationToken = null)
    {
        var builder = new FlatBufferBuilder(4096);

        PlayerCustomData.StartPlayerCustomData(builder);
        PlayerCustomData.AddCustomExp(builder, playerState[PlayerDataColumn.CustomExp] as long? ?? 0);
        PlayerCustomData.AddCustomLevel(builder, playerState[PlayerDataColumn.CustomLevel] as int? ?? 1);
        var offset = PlayerCustomData.EndPlayerCustomData(builder);
        builder.Finish(offset.Value);
        return Task.FromResult(builder.SizedByteArray());
    }

    public void UpdatePlayerExtendDataByUserAction(string actionType, byte[] actionParameters, PlayerState playerState)
    {
        Action<byte[], PlayerState> handler = actionType.ToLower() switch
        {
            "gainexp" => (actionParameters, playerState) => 
            {
                int gainExp = BitConverter.ToInt32(actionParameters, 0);
                var currentCustomExp = playerState[PlayerDataColumn.CustomExp] as long? ?? 0;
                playerState[PlayerDataColumn.CustomExp] =  currentCustomExp + gainExp;
            },
            _ => (actionParameters, playerState) => { }
        };

        handler(actionParameters, playerState);
    }

    public byte[] SerializePlayerExtendData(Dictionary<string, object?> playerState, CancellationToken? cancellationToken = null)
    {
        // Your serializer goes here. I used FlatBuffer.
        FlatBufferBuilder builder = new(4096);
        PlayerCustomData.StartPlayerCustomData(builder);
        PlayerCustomData.AddCustomExp(builder, playerState[PlayerDataColumn.CustomExp] as long? ?? 0);
        PlayerCustomData.AddCustomLevel(builder, playerState[PlayerDataColumn.CustomLevel] as int? ?? 1);
        builder.Finish(PlayerCustomData.EndPlayerCustomData(builder).Value);
        return builder.SizedByteArray(); 
    }

    public Dictionary<string, object?> DeserializePlayerExtendData(byte[] data)
    {
        PlayerCustomData playerCustomData = PlayerCustomData.GetRootAsPlayerCustomData(new ByteBuffer(data));

        return new Dictionary<string, object?>
        {
            { PlayerDataColumn.CustomExp, playerCustomData.CustomExp },
            { PlayerDataColumn.CustomLevel, playerCustomData.CustomLevel }
        };
    }
};




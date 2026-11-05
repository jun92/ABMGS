

using Google.FlatBuffers;
using SyncnetPlatform.Actors;
using TGame.Packets;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Silo.TttGame.Models;
using SyncnetPlatform.Interfaces.Actors;

namespace Silo.Player;

public class TttGamePlayerExtendData : IPlayerDataExtend
{
    private int _winCount = 0;
    private int _loseCount = 0;
    private int _playCount = 0;
    
    public byte[] Serialize(IReadOnlyDictionary<string, object?> playerState)
    {
        FlatBufferBuilder builder = new (4096);
        TGamePlayerCustomData.StartTGamePlayerCustomData(builder);
        TGamePlayerCustomData.AddWinCount(builder, (int)(playerState[TttGamePlayerDataExtendDefinition.WinCount] ?? 0));
        TGamePlayerCustomData.AddLoseCount(builder, (int)(playerState[TttGamePlayerDataExtendDefinition.LoseCount] ?? 0));
        TGamePlayerCustomData.AddPlayCount(builder, (int)(playerState[TttGamePlayerDataExtendDefinition.PlayCount] ?? 0));
        builder.Finish(TGamePlayerCustomData.EndTGamePlayerCustomData(builder).Value);
        return builder.SizedByteArray();
    }

    public void Initialize(IReadOnlyDictionary<string, object?> state)
    {
        FillInnerState(
            (int)(state[TttGamePlayerDataExtendDefinition.WinCount] ?? 0),
            (int)(state[TttGamePlayerDataExtendDefinition.LoseCount] ?? 0),
            (int)(state[TttGamePlayerDataExtendDefinition.PlayCount] ?? 0)
            );
    }
   
    public Dictionary<string, object?> ToDictionary(byte[] data)
    {
        TGamePlayerCustomData customData = TGamePlayerCustomData.GetRootAsTGamePlayerCustomData(new ByteBuffer(data));
        FillInnerState(customData.WinCount, customData.LoseCount, customData.PlayCount);
        return new Dictionary<string, object?>
        {
            {TttGamePlayerDataExtendDefinition.WinCount, customData.WinCount},
            {TttGamePlayerDataExtendDefinition.LoseCount, customData.LoseCount},
            {TttGamePlayerDataExtendDefinition.PlayCount, customData.PlayCount},
        };
    }

    public Dictionary<string, object?> ToDictionary()
    {
        return new Dictionary<string, object?>
        {
            {TttGamePlayerDataExtendDefinition.WinCount, _winCount},
            {TttGamePlayerDataExtendDefinition.LoseCount, _loseCount},
            {TttGamePlayerDataExtendDefinition.PlayCount, _playCount},
        };
    }

    private void FillInnerState(int winCount, int loseCount, int playCount)
    {
        _winCount = winCount;
        _loseCount = loseCount;
        _playCount = playCount;
    }
}

public static class ActionCommand
{
    public const string GotWin = "Win";
    public const string GotLost = "Lost";
}

// TGame means Tic-Tac-Toe Game.
public class TttGamePlayerBehavior(IPlayerDataExtend playerExtendData) : IPlayerCustomBehavior
{

    public byte[] Serialize(IReadOnlyDictionary<string, object?> playerState)
    {
        return GetPlayerCustomState().Serialize(playerState);
    }

    public IPlayerDataExtend GetPlayerCustomState() => playerExtendData; 

    public Task<bool> OnLoginAsync(PlayerState playerData, CancellationToken? cancellationToken = null)
    {
        // Storing them into your own.
        playerExtendData.Initialize(playerData.Extension);
        
        // Do something if you need pre-processing on your data. then return true for updating database.
        
        return Task.FromResult(false); // no need to update database. true if it needs.
    }

    public Task<bool> OnLogoutAsync(CancellationToken? cancellationToken = null)
    {
        
        return Task.FromResult(false); // return true if you need to update database.
    }

    public bool UpdatePlayerExtendDataByPlayRoomResult(string playRoomResultType, byte[] updatedData, PlayerState playerState)
    {
        throw new NotImplementedException();
    }

    public bool PatchPlayerExtendData(byte[] patchData, PlayerState playerState)
    {
        // Use your favorite serialize/deserialize methods here. I use FlatBuffer here.
        TGamePlayerExtendDataPatchset patchSet = TGamePlayerExtendDataPatchset.GetRootAsTGamePlayerExtendDataPatchset(new ByteBuffer(patchData));
        int itemCount = patchSet.PatchInfoLength;
        for (int i = 0; i < patchSet.PatchInfoLength; i++)
        {
            TGamePlayerExtendDataPatchParam? aPatch = patchSet.PatchInfo(i);
            if (aPatch == null) continue;

            // Important part: Update your fields as the data(=patch set) 
            string? targetKey = aPatch.Value.IncreaseField switch
            {
                not null and TttGamePlayerDataExtendDefinition.WinCount =>
                    TttGamePlayerDataExtendDefinition.WinCount,
                not null and TttGamePlayerDataExtendDefinition.LoseCount =>
                    TttGamePlayerDataExtendDefinition.LoseCount,
                _ => null
            };
            if (targetKey is not null)
            {
                int current = playerState[targetKey] is int val ? val : 0;
                playerState[targetKey] = current +  aPatch.Value.IncreaseAmount;
            }
        }
        return true;
    }

    public void OnCreatePlayRoom(PlayerState playerState, Guid playRoomId, byte[]? roomState)
    {
    }
    public void OnJoinPlayRoom(PlayerState playerState, Guid playRoomId, bool isOwner, byte[]? roomState)
    {
    }
    public void OnLeavePlayRoom(PlayerState playerState, Guid playRoomId)
    {
        
    }
    
    public void UpdatePlayerExtendDataByUserAction(string actionType, byte[] actionParameters, PlayerState playerState)
    {
        // Func<byte[], PlayerState,  int> handler = actionType switch
        // {
        //     ActionCommand.GotWin => (data, state) =>
        //     {
        //         state[TttGamePlayerDataExtendCreater.WinCount] = (int)state[TttGamePlayerDataExtendCreater.WinCount] + 1;
        //         state[TttGamePlayerDataExtendCreater.PlayCount] = (int)state[TttGamePlayerDataExtendCreater.PlayCount] + 1;
        //     },
        //     ActionCommand.GotLost => (data, state) => { return 1;},
        // };
        // handler(actionParameters, playerState);
    }

}

using OrleansCodeGen.Orleans;
using SyncnetPlatform.Actors;
using System;
using System.Collections.Generic;
using System.Linq;

namespace SyncnetPlatform.Network.Buffers;

public record SendEntity(string PacketType, byte[] Data,  Func<PlayRoomMember, bool> FilterFunc);

public interface IPlayRoomSendBuffer
{
    void PushSendQueue(string packetType, byte[] data, Func<PlayRoomMember, bool> filterFunc);
    SendEntity? PopSendQueue();
    int GetCount();
}

public class PlayRoomSendBuffer : IPlayRoomSendBuffer
{
    private readonly Queue<SendEntity> _sendQueue = new();
    
    public void PushSendQueue(string packetType, byte[] data, Func<PlayRoomMember, bool> filterFunc)
    {
        SendEntity sendEntity = new(packetType, data, filterFunc);
        _sendQueue.Enqueue(sendEntity);
    }

    public SendEntity? PopSendQueue()
    {
        return GetCount() == 0 ? null : _sendQueue.Dequeue();
    }

    public int GetCount()
    {
        return _sendQueue.Count;
    }
}

using SyncnetPlatform.Actors;

namespace SyncnetPlatform.Network.Buffers;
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

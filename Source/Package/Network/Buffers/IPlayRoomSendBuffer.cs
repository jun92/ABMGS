
using OrleansCodeGen.Orleans;
using SyncnetPlatform.Actors;
using System;
using System.Collections.Generic;
using System.Linq;

namespace SyncnetPlatform.Network.Buffers;

public interface IPlayRoomSendBuffer
{
    void PushSendQueue(string packetType, byte[] data, Func<PlayRoomMember, bool> filterFunc);
    SendEntity? PopSendQueue();
    int GetCount();
}
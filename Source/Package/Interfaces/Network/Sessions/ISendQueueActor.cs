using Orleans;
using System.Threading.Tasks;

namespace SyncnetPlatform.Interfaces.Network.Sessions;

[Alias("SyncnetPlatform.Interfaces.Network.Sessions.ISendQueueActor")]
public interface ISendQueueActor : IGrainWithGuidKey
{
    [Alias("Register")]
    Task Register(ISendQueueObserver observer);
    [Alias("Unregister")]
    Task Unregister();
    [Alias("Push")]
    Task Push(byte[] data);
    [Alias("IsValid")]
    Task IsValid();
}

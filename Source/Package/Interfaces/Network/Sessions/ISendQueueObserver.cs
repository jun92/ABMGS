namespace SyncnetPlatform.Interfaces.Network.Sessions;

[Alias("SyncnetPlatform.Interfaces.Network.Sessions.ISendQueueObserver")]
public interface ISendQueueObserver : IGrainObserver
{
    [Alias("PushDataAsync")]
    Task PushDataAsync(byte[] data);
}

using SyncnetPlatform.Interfaces.Network.Sessions;

namespace SyncnetPlatform.Network.Sessions;

public class SendQueueActor : Grain, ISendQueueActor
{
    private ISendQueueObserver? _sendQueueObserver = null;
    public Task Register(ISendQueueObserver observer)
    {
        _sendQueueObserver = observer;
        return Task.CompletedTask;
    }

    public Task Unregister()
    {
        _sendQueueObserver = null;
        return Task.CompletedTask;
    }

    public async Task Push(byte[] data)
    {
        if(_sendQueueObserver is not null)
        {
            await _sendQueueObserver.PushDataAsync(data);
        }
    }

    public Task IsValid()
    {
        return Task.FromResult(_sendQueueObserver != null);
    }
}

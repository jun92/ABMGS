using Microsoft.AspNetCore.Mvc.ModelBinding.Binders;
using Microsoft.Extensions.Logging;
using SyncnetPlatform.Interfaces.Actors;
using SyncnetPlatform.Interfaces.Network.Handlers;
using SyncnetPlatform.Interfaces.Network.Sessions;
using SyncnetPlatform.Exceptions;
using System.IO;
using System.Net.WebSockets;
using System.Threading.Channels;
using SyncnetPlatform.Extensions;
using System.Diagnostics;
using SyncnetPlatform.Utils.Telemetry;

namespace SyncnetPlatform.Network.Sessions;

public class GameSessionService(
    ILogger<GameSessionService> logger,
    IClusterClient clusterClient,
    SyncnetMetricsService syncnetMetricsService)
    : IGameSessionService, ISendQueueObserver
{
    protected readonly struct PendingSendPacket(byte[] data, ActivityContext parentContext)
    {
        public byte[] Data { get; } = data;
        public ActivityContext ParentContext { get; } = parentContext;
    }

    private readonly Channel<PendingSendPacket> _sendingQueueChannel = Channel.CreateBounded<PendingSendPacket>(new BoundedChannelOptions(100)
    {
        FullMode = BoundedChannelFullMode.Wait,
        SingleReader = true,
        SingleWriter = false,
        AllowSynchronousContinuations = false,
        Capacity = 100 // TODO: Should go to config something later.
    });
    private ISendQueueObserver? _sendDataObserver = null;
    private Task? _sendLoopTask;

    public async Task PushDataAsync(byte[] data)
    {
        ActivityContext parentContext = default;
        if( RequestContext.Get("traceparent") is string traceparent && ActivityContext.TryParse(traceparent, null, out ActivityContext parsedContext))
        {
            parentContext = parsedContext;
        }
        else
        {
            parentContext = Activity.Current?.Context ?? default;
        }
        await _sendingQueueChannel.Writer.WriteAsync(new PendingSendPacket(data, parentContext));
    }

    protected async Task SendDataLoop(
        WebSocket socket, 
        Channel<PendingSendPacket> channel, 
        CancellationToken sendLoopExitToken)
    {
        try
        {
            await foreach (PendingSendPacket pending in channel.Reader.ReadAllAsync(sendLoopExitToken))
            {
                if (socket.State != WebSocketState.Open) break;

                using Activity? sendActivity = SyncnetTelemetry.Trace.StartActivity(
                    "SendResponse", 
                    ActivityKind.Internal, 
                    parentContext: pending.ParentContext);

                await socket.SendAsync(
                    new ArraySegment<byte>(pending.Data),
                    WebSocketMessageType.Binary,
                    true,
                    sendLoopExitToken);
            }
        }
        catch(ObjectDisposedException ex)
        {
            logger.LogWarning(ex, "Socket disposed.");
        }
        catch(InvalidOperationException ex)
        {
            logger.LogWarning(ex, "Socket disabled.");
        }
        catch(WebSocketException ex)
        {
            logger.LogError(ex, "Socket operation error in SendAsync");
        }
        catch(OperationCanceledException ex)
        {
            logger.LogInformation(ex, "Sending Loop was canceled. Shutting down.");
            //Triggered by on purpose.
        }
        catch(Exception ex)
        {
            logger.LogError(ex, "Exception in Sending Loop");
        }
    }
    protected void RunSendingLoopTask(WebSocket socket, CancellationToken sendLoopExitToken)
    {
        _sendLoopTask = Task.Run(() => SendDataLoop(socket, _sendingQueueChannel, sendLoopExitToken), sendLoopExitToken);
    }

    protected async Task RegisterObserverForSendDataEvent(Guid playerId)
    {
        _sendDataObserver = clusterClient.CreateObjectReference<ISendQueueObserver>(this);
        ISendQueueActor sendDataGrain = clusterClient.GetGrain<ISendQueueActor>(playerId);
        await sendDataGrain.Register(_sendDataObserver);
    }
    protected async Task UnregisterObserver(Guid playerId)
    {
        ISendQueueActor sendDataGrain = clusterClient.GetGrain<ISendQueueActor>(playerId);
        await sendDataGrain.Unregister();
        if (_sendDataObserver is { } sdo) clusterClient.DeleteObjectReference<ISendQueueObserver>(sdo);
        _sendDataObserver = null;

    }
    protected async Task RunGameLoop(Guid playerId, WebSocket SocketObject, CancellationToken mainLoopExitToken)
    {
        IPlayerActor playerActor = clusterClient.GetGrain<IPlayerActor>(playerId);
        await playerActor.SetOnline(true);

        byte[] receiveBuffer = new byte[4096];
        using MemoryStream ms = new MemoryStream();
        bool exitLoop = false;

        syncnetMetricsService.AddConnection();

        try
        {
            while (!mainLoopExitToken.IsCancellationRequested && !exitLoop)
            {
                ms.SetLength(0);
                while (true)
                {
                    ValueWebSocketReceiveResult result;
                    try
                    {
                        result = await SocketObject.ReceiveAsync(new Memory<byte>(receiveBuffer), mainLoopExitToken);
                    }
                    catch(OperationCanceledException)
                    {
                        // Exit with nothing wrong
                        exitLoop = true;
                        break;
                    }
                    catch(WebSocketException ex)
                    {
                        // Abnormal socket exception and closure.
                        logger.LogWarning(ex, "Socket closed abnormally.");
                        SocketObject.Abort();
                        exitLoop = true;
                        break;
                    }
                    catch(FlatBufferPacketBuildException e)
                    {
                        logger.LogCritical(e, "FlatBuffer Exception");
                        exitLoop = true;
                        break;
                    }

                    if (result.MessageType == WebSocketMessageType.Close || result.Count == 0)
                    {
                        try
                        {
                            await SocketObject.CloseAsync(
                                WebSocketCloseStatus.NormalClosure,
                                "Socket Closed",
                                mainLoopExitToken);
                        }
                        catch(WebSocketException ex)
                        {
                            logger.LogError(ex, "WebSocket exception while closing it: {MethodName}", nameof(RunGameLoop));
                        }
                        exitLoop = true;
                        break;
                    }

                    ms.Write(receiveBuffer, 0, result.Count);

                    if (result.EndOfMessage)
                    {
                        await playerActor.PushRecievedData(ms.ToArray());
                        break;
                    }
                }
            }
        }
        finally
        {
            await playerActor.SetOnline(false);
            syncnetMetricsService.RemoveConnection();
        }
    }
    public async Task StartGameSession(Guid uniquePlayerId, WebSocket socketObject)
    {
        ArgumentNullException.ThrowIfNull(socketObject);
        uniquePlayerId.ThrowIfInvalidGuid();
        
        using CancellationTokenSource mainLoopExitTokenCts = new CancellationTokenSource();
        var mainLoopExitToken = mainLoopExitTokenCts.Token;
        
        try
        {
            await RegisterObserverForSendDataEvent(uniquePlayerId);
            RunSendingLoopTask(socketObject, mainLoopExitToken);
            await RunGameLoop(uniquePlayerId, socketObject, mainLoopExitToken);
        }
        catch(Exception ex)
        {
            logger.LogError(ex, "Error in GameSessionLoop");
        }
        
        finally
        {
            await FlushSendQueue();
            await UnregisterObserver(uniquePlayerId);
            await ShutdownSocket(socketObject);
        }
    }

    protected async Task FlushSendQueue()
    {
        _sendingQueueChannel?.Writer.TryComplete();
        if (_sendLoopTask is not null)
        {
            await _sendLoopTask;
        }
    }
    protected async Task ShutdownSocket(WebSocket socket)
    {
        try
        {
            if (socket.State == WebSocketState.Open || 
                socket.State == WebSocketState.CloseReceived)
            {
                await socket.CloseAsync(
                    WebSocketCloseStatus.NormalClosure, 
                    nameof(WebSocketCloseStatus.NormalClosure), 
                    CancellationToken.None);
            }
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Error while closing WebSocket");
        }
        finally
        {
            socket.Dispose();
        }
    }
}

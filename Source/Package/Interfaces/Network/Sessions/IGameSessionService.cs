using System.Net.WebSockets;

namespace SyncnetPlatform.Interfaces.Network.Sessions;

public interface IGameSessionService
{
    Task StartGameSession(Guid uniquePlayerId, WebSocket webSocket);
}
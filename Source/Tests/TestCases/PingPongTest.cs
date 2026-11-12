using SyncnetPlatform.Protocols.Generated;
using System.Net.WebSockets;
using Xunit.Abstractions;

namespace SyncnetPlatform.Tests.TestCases;

[Collection("AspireCollection")]
public class PingPongTests(AspireAppFixture fixture, ITestOutputHelper output) : TestBase(fixture, output)
{
    [Fact]
    public async Task PingPongTestWithGuestAuth()
    {
        ClientWebSocket wsClient = await CreateAuthoredWebSocket();

        (WebSocketReceiveResult result, PacketWrapper packetWrapper) = await SendAndReceive(wsClient, BuildPingPacket(1));

        Assert.True(result.EndOfMessage);
        Assert.NotEqual(0, result.Count);
        Assert.Equal(SystemPacket.Pong, packetWrapper.SystemPacketType);

        Pong pong = packetWrapper.SystemPacketAsPong();
        
        Assert.Equal(2, pong.Seq);

        await CloseAuthoredWebSocket(wsClient);
    }
}
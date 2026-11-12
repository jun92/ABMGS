using SyncnetPlatform.Extensions;
using SyncnetPlatform.Protocols.Generated;
using System.Net.WebSockets;
using Xunit.Abstractions;

namespace SyncnetPlatform.Tests.TestCases;

[Collection("AspireCollection")]
public class PlayerTests(AspireAppFixture fixture, ITestOutputHelper output) : TestBase(fixture, output)
{
    [Fact]
    public async Task PlayerNameUpdateText()
    {
        ClientWebSocket wsClient = await CreateAuthoredWebSocket();

        string randomPlayerName = "Guest" + CreateRandomString(6);

        (WebSocketReceiveResult result, PacketWrapper packetWrapper) = await SendAndReceive(wsClient, BuildUpdatePlayerNamePacket(randomPlayerName));

        Output.WriteLine($"Count: {result.Count}");
        Assert.True(result.EndOfMessage);
        Assert.NotEqual(0, result.Count);

        Assert.Equal(SystemPacket.ResUpdatePlayerName, packetWrapper.SystemPacketType);
        Assert.Equal(PacketErrorCodes.Success, packetWrapper.SystemPacketAsResUpdatePlayerName().Result);

        (result, packetWrapper) = await SendAndReceive(wsClient, BuildReqUserInfoPacket());

        Assert.True(result.EndOfMessage);

        Assert.Equal(randomPlayerName, packetWrapper.SystemPacketAsResUserInfo().Name);

        await CloseAuthoredWebSocket(wsClient);
    }

    [Fact]
    public async Task PlayerNameUpdateTwice_db_backward_compatibility_test()
    {
        ClientWebSocket wsClient = await CreateAuthoredWebSocket("1234567");
        string randomPlayerName = "Guest" + CreateRandomString(6);

        (WebSocketReceiveResult result, PacketWrapper packetWrapper) = await SendAndReceive(wsClient, BuildUpdatePlayerNamePacket(randomPlayerName));

        Output.WriteLine($"Count: {result.Count}");
        Assert.True(result.EndOfMessage);
        Assert.NotEqual(0, result.Count);

        Assert.Equal(SystemPacket.ResUpdatePlayerName, packetWrapper.SystemPacketType);
        Assert.Equal(PacketErrorCodes.Success, packetWrapper.SystemPacketAsResUpdatePlayerName().Result);

        (result, packetWrapper) = await SendAndReceive(wsClient, BuildReqUserInfoPacket());

        Assert.True(result.EndOfMessage);

        Assert.Equal(randomPlayerName, packetWrapper.SystemPacketAsResUserInfo().Name);

        await CloseAuthoredWebSocket(wsClient);
    }
    [Fact]
    public async Task DirectDeliveryDataTest()
    {
        ClientWebSocket wsClient1 = await CreateAuthoredWebSocket();
        ClientWebSocket wsClient2 = await CreateAuthoredWebSocket();

        byte[] getUserInfoPacket = BuildReqUserInfoPacket();

        //Get Client1 User info
        await SendDataAsync(wsClient1, getUserInfoPacket);
        (WebSocketReceiveResult result, PacketWrapper packetWrapper) = await ReceiveAsync(wsClient1);
        ResUserInfo userInfoClient1 = packetWrapper.SystemPacketAsResUserInfo();
        Guid player1Id = userInfoClient1.Id.ToGuid();
        Assert.NotEqual(Guid.Empty, player1Id);

        //Get Client2 User info
        await SendDataAsync(wsClient2, getUserInfoPacket);
        (result, packetWrapper) = await ReceiveAsync(wsClient2);
        ResUserInfo userInfoClient2 = packetWrapper.SystemPacketAsResUserInfo();
        Guid player2Id = userInfoClient2.Id.ToGuid();
        Assert.NotEqual(Guid.Empty, player2Id);

        // Two different accounts.
        Assert.NotEqual(player1Id, player2Id);


        string messageToSend = "Hello Friend";
        byte[] reqDirectMessage = BuildReqDirectDeliveryDataPacket(player2Id, messageToSend, DirectDeliveryDataType.Whipher);
        await SendDataAsync(wsClient1, reqDirectMessage);

        (result, packetWrapper) = await ReceiveAsync(wsClient2);
        OnDirectDeliveryData onDirectDeliveryData = packetWrapper.SystemPacketAsOnDirectDeliveryData();
        Assert.Equal(DirectDeliveryDataType.Whipher, onDirectDeliveryData.DataType);
        Assert.Equal(messageToSend, onDirectDeliveryData.Data);

        (result, packetWrapper) = await ReceiveAsync(wsClient1);
        ResDirectDeliveryData resDirectDeliveryData = packetWrapper.SystemPacketAsResDirectDeliveryData();
        Assert.Equal(PacketErrorCodes.Success, resDirectDeliveryData.Result);

        await CloseAuthoredWebSocket(wsClient1);
        await CloseAuthoredWebSocket(wsClient2);    

    }
    [Fact]
    public async Task DirectDeliveryFailTest()
    {
        ClientWebSocket wsClient1 = await CreateAuthoredWebSocket();

        byte[] getUserInfoPacket = BuildReqUserInfoPacket();

        //Get Client1 User info
        await SendDataAsync(wsClient1, getUserInfoPacket);
        (WebSocketReceiveResult result, PacketWrapper packetWrapper) = await ReceiveAsync(wsClient1);
        ResUserInfo userInfoClient1 = packetWrapper.SystemPacketAsResUserInfo();
        Guid player1Id = userInfoClient1.Id.ToGuid();
        Assert.NotEqual(Guid.Empty, player1Id);

        var player2Id = Guid.NewGuid();

        string messageToSend = "Hello Friend";
        byte[] reqDirectMessage = BuildReqDirectDeliveryDataPacket(player2Id, messageToSend, DirectDeliveryDataType.Whipher);
        await SendDataAsync(wsClient1, reqDirectMessage);

        (result, packetWrapper) = await ReceiveAsync(wsClient1);

        ResDirectDeliveryData resDirectDeliveryData = packetWrapper.SystemPacketAsResDirectDeliveryData();
        Assert.Equal(PacketErrorCodes.PlayerOffline, resDirectDeliveryData.Result);

        await CloseAuthoredWebSocket(wsClient1);

    }
}
namespace SyncnetPlatform.Exceptions;

[GenerateSerializer]
public class FlatBufferPacketBuildException(string message, Exception ex) : Exception(message, ex);

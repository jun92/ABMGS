namespace SyncnetPlatform.PacketBuilder;

internal interface IPacketByteArrayBuilder<TArgs> where TArgs: IPacketBuildArgs
{
    byte[] Build(TArgs args);
}



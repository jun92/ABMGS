using System;

namespace SyncnetPlatform.Network.Attributes;

[AttributeUsage(AttributeTargets.Method, Inherited = false)]
public sealed class PacketHandlerAttribute(Type packetType) : Attribute
{
    public Type PacketType { get; } = packetType;
}

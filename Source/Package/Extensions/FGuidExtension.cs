using Google.FlatBuffers;
using SyncnetPlatform.Protocols.Generated;
using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;

namespace SyncnetPlatform.Extensions;

public static class FGuidExtension
{
    public static Offset<GuidType> ToGuidType(this Guid guid, FlatBufferBuilder builder)
    {
        Span<byte> guidBytes = stackalloc byte[16];
        MemoryMarshal.TryWrite(guidBytes, guid);

        ulong low = BitConverter.ToUInt64(guidBytes.Slice(0, 8));
        ulong high = BitConverter.ToUInt64(guidBytes.Slice(8, 8));

        return GuidType.CreateGuidType(builder, low, high);
    }

    private static Guid ToGuid(this GuidType guidType)
    {
        Span<byte> guidBytes = stackalloc byte[16];
        BitConverter.TryWriteBytes(guidBytes.Slice(0, 8), guidType.Low);
        BitConverter.TryWriteBytes(guidBytes.Slice(8, 8), guidType.High);
        return MemoryMarshal.Read<Guid>(guidBytes);
    }

    public static Guid ToGuid(this GuidType? guidType)
    {
        return guidType?.ToGuid() ?? Guid.Empty;
    }
    
    public static void ThrowIfInvalidGuid(this Guid guid)
    {
        if(guid == Guid.Empty)
        {
            throw new ArgumentException("Invalid(empty) Guid", nameof(guid));
        }
    }
}

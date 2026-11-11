using Google.FlatBuffers;
using SyncnetPlatform.Extensions;
using SyncnetPlatform.Network.Utils;
using SyncnetPlatform.Protocols.Generated;

namespace SyncnetPlatform.PacketBuilder.PacketBuilders;


internal class ReqDirectDeliveryDataPacketBuilder : PacketBABuilder<ReqDirectDeliveryDataArgs>
{
    public override byte[] Build(ReqDirectDeliveryDataArgs args)
    {
        FlatBufferBuilder builder = CreateBuilder();

        StringOffset m = builder.CreateString(args.Message);

        ReqDirectDeliveryData.StartReqDirectDeliveryData(builder);
        ReqDirectDeliveryData.AddToPlayerId(builder, args.ToPlayerId.ToGuidType(builder));
        ReqDirectDeliveryData.AddData(builder, m);
        ReqDirectDeliveryData.AddDataType(builder, args.DateType);

        return Wrap(
            builder, 
            SystemPacket.ReqDirectDeliveryData, 
            ReqDirectDeliveryData.EndReqDirectDeliveryData(builder).Value);
    }
}

internal class ResDirectDeliveryDataPacketBuilder : PacketBABuilder<ResDirectDeliveryDataArgs>
{
    public override byte[] Build(ResDirectDeliveryDataArgs args)
    {
        FlatBufferBuilder builder = CreateBuilder();
        Offset<ResDirectDeliveryData> data = ResDirectDeliveryData.CreateResDirectDeliveryData(
            builder, 
            args.ErrorCode);
        return Wrap(builder, SystemPacket.ResDirectDeliveryData, data.Value);

    }
}
internal class OnDirectDeliveryDataPacketBuilder : PacketBABuilder<OnDirectDeliveryDataArgs>
{
    public override byte[] Build(OnDirectDeliveryDataArgs args)
    {
        FlatBufferBuilder builder = CreateBuilder();
        StringOffset messageOffset = builder.CreateString(args.Message);
        OnDirectDeliveryData.StartOnDirectDeliveryData(builder);
        OnDirectDeliveryData.AddFromPlayerId(builder, args.FromPlayerId.ToGuidType(builder));
        OnDirectDeliveryData.AddData(builder, messageOffset);
        OnDirectDeliveryData.AddDataType(builder, args.DataType);

        return Wrap(
            builder, 
            SystemPacket.OnDirectDeliveryData, 
            OnDirectDeliveryData.EndOnDirectDeliveryData(builder).Value);
    }
}

internal class OnPlayerExtendDataPatchedPacketBuilder : PacketBABuilder<OnPlayerExtendDataPatchedArgs>
{
    public override byte[] Build(OnPlayerExtendDataPatchedArgs args)
    {
        FlatBufferBuilder builder = CreateBuilder();
        VectorOffset dataOffset =
            OnPlayerExtendDataPatched.CreatePatchedPlayerDataVector(builder, args.PatchedPlayerData);
        OnPlayerExtendDataPatched.StartOnPlayerExtendDataPatched(builder);
        OnPlayerExtendDataPatched.AddPatchedPlayerData(builder, dataOffset);
        return Wrap(builder, SystemPacket.OnPlayerExtendDataPatched, OnPlayerExtendDataPatched.EndOnPlayerExtendDataPatched(builder).Value);
    }
}
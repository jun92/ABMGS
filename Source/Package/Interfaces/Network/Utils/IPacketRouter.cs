using Google.FlatBuffers;
using SyncnetPlatform.Interfaces.Actors;
using SyncnetPlatform.Interfaces.Network.Handlers;
using SyncnetPlatform.Protocols.Generated;
using System.Threading.Tasks;

namespace SyncnetPlatform.Interfaces.Network.Utils;

public interface IPacketRouter
{
    void BuildPacketHandlerFunctions<TPacketHandler>(TPacketHandler handler) where TPacketHandler : IPacketHandler;
    void BuildParamExtractionFuncs<TPacketWrapper>() where TPacketWrapper : IFlatbufferObject;
    Task Execute(object packet);
}

namespace SyncnetPlatform.Interfaces.Network.Utils;

public interface IFuncWrapper
{
    void Invoke(object data);
    Type ParameterType { get; }
}

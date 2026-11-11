using SyncnetPlatform.Interfaces.Network.Utils;

namespace SyncnetPlatform.Network.Utils;

public class FuncWrapper<T>(Action<T> action) : IFuncWrapper
{
    public Type ParameterType => typeof(T);

    public void Invoke(object data) => action((T)data);
}

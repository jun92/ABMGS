using SyncnetPlatform.Authentication.SyncnetAuthProvider;

namespace SyncnetPlatform.Repositories;
public interface IExternalIdentityRepository
{
    Task<Guid> GetOrCreate(IdProviderType idProviderType, string idExternal);
    Task Remove(IdProviderType idProviderType, string idExternal);
}

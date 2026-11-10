namespace SyncnetPlatform.Authentication.SyncnetAuthProvider;
public interface ISyncnetAuthenticationService
{
    Task<string> GetPlayerIdByGooglePlayAuth(string serverAuthCode);
    Task<Guid> GetPlayerIdByGuest(string identifier);
}

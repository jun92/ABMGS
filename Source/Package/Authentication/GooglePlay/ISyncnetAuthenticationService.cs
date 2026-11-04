namespace SyncnetPlatform.Authentication.GooglePlay
{
    public interface ISyncnetAuthenticationService
    {
        Task<string> GetPlayerIdByGooglePlayAuth(string serverAuthCode);
        Task<Guid> GetPlayerIdByGuest(string identifier);
    }
}
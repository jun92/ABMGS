namespace SyncnetPlatform.Authentication.GooglePlay
{
    public interface IGooglePlayAuthenticationService
    {
        Task<string> Auth(string serverAuthCode);
    }
}
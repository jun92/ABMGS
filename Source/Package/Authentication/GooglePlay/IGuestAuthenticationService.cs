namespace SyncnetPlatform.Authentication.GooglePlay
{
    public interface IGuestAuthenticationService
    {
        Task<Guid> Auth(string identifier);
    }
}
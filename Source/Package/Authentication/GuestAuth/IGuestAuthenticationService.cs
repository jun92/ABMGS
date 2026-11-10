namespace SyncnetPlatform.Authentication.GuestAuth;
public interface IGuestAuthenticationService
{
    Task<Guid> Auth(string identifier);
}

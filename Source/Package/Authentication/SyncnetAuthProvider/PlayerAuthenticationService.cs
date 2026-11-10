using SyncnetPlatform.Authentication.GooglePlay;
using SyncnetPlatform.Authentication.GuestAuth;

namespace SyncnetPlatform.Authentication.SyncnetAuthProvider;
public class PlayerAuthenticationService(
    IGooglePlayAuthenticationService googleAuthService,
    IGuestAuthenticationService guestAuthService)
    : ISyncnetAuthenticationService
{
    public async Task<string> GetPlayerIdByGooglePlayAuth(string serverAuthCode)
    {
        return await googleAuthService.Auth(serverAuthCode);
    }
    public async Task<Guid> GetPlayerIdByGuest(string identifier)
    {
        return await guestAuthService.Auth(identifier);
    }
}

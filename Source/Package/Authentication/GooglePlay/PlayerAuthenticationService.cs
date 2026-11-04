namespace SyncnetPlatform.Authentication.GooglePlay
{
    public class PlayerAuthenticationService : ISyncnetAuthenticationService
    {
        private readonly IGooglePlayAuthenticationService _googleAuthService;
        private readonly IGuestAuthenticationService _guestAuthService;

        public PlayerAuthenticationService(
            IGooglePlayAuthenticationService googleAuthService,
            IGuestAuthenticationService guestAuthService)
        {
            _googleAuthService = googleAuthService;
            _guestAuthService = guestAuthService;
        }

        public async Task<string> GetPlayerIdByGooglePlayAuth(string serverAuthCode)
        {
            return await _googleAuthService.Auth(serverAuthCode);
        }
        public async Task<Guid> GetPlayerIdByGuest(string identifier)
        {
            return await _guestAuthService.Auth(identifier);
        }
    }
}
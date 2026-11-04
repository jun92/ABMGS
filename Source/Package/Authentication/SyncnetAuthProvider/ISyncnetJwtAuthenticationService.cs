namespace SyncnetPlatform.Authentication.SyncnetAuthProvider
{
    public interface ISyncnetJwtAuthenticationService
    {
        string IssueNewToken(string playerId, string idProvider);
    }
}
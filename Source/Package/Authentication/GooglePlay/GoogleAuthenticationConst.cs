namespace SyncnetPlatform.Authentication.GooglePlay
{
    public static class GoogleAuthenticationConst
    {
        public const string TokenRequestUrl = "https://oauth2.googleapis.com/token";
        public static readonly string[] Issuers = ["accounts.google.com", "https://accounts.google.com"];
        public const string GrantType = "authorization_code";
        public const string RedirectUri = "postmessage";
    }
}
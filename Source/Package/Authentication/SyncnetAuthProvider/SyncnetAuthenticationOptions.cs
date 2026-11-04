using System.ComponentModel.DataAnnotations;

namespace SyncnetPlatform.Authentication.SyncnetAuthProvider
{
    public class SyncnetAuthenticationOptions
    {
        [Required] public string Issuer { get; set; } = string.Empty;
        [Required] public string Audience { get; set; } = string.Empty;
        [Required] public string SecretKey { get; set; } = string.Empty;
        [Required] public int AccessTokenExpiresInMins { get; set; }
    }
}
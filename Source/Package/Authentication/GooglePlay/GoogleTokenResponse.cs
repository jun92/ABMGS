using System.ComponentModel.DataAnnotations;

namespace SyncnetPlatform.Authentication.GooglePlay;
public class GoogleTokenResponse
{
    [Required] public string AccessToken { get; set; } = string.Empty;
    [Required] public string IdToken { get; set; } = string.Empty;
    [Required] public string RefreshToken { get; set; } = string.Empty;
    [Required] public int ExpiresIn { get; set; } 
}

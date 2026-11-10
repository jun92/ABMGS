using System.ComponentModel.DataAnnotations;

namespace SyncnetPlatform.Authentication.GooglePlay;
public class GoogleTokenResponse
{
    [Required] public string AccessToken { get; init; } = string.Empty;
    [Required] public string IdToken { get; init; } = string.Empty;
    [Required] public string RefreshToken { get; init; } = string.Empty;
    [Required] public int ExpiresIn { get; init; } 
}

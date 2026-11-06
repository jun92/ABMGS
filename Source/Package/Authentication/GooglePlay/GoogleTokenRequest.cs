using System.ComponentModel.DataAnnotations;

namespace SyncnetPlatform.Authentication.GooglePlay;
public class GoogleTokenRequest
{
    [Required] public string Code { get; set; } = string.Empty;
    [Required] public string ClientId { get; set; } = string.Empty;
    [Required] public string ClientSecret { get; set; } = string.Empty;
    [Required] public string RedirectUri { get; set; } = string.Empty;
    [Required] public string GrantType { get; set; } = string.Empty;
}

using System.ComponentModel.DataAnnotations;

namespace SyncnetPlatform.Authentication.GooglePlay;
public class GoogleAuthenticationConfiguration
{
    [Required] public string ClientId { get; set; } = string.Empty;
    [Required] public string ClientSecret { get; set; } = string.Empty;

}

using System.ComponentModel.DataAnnotations;

namespace SyncnetPlatform.Authentication.GooglePlay
{
    public class GoogleTokenResponse
    {
        [Required] public string access_token { get; set; } = String.Empty;
        [Required] public string id_token { get; set; } = String.Empty;
        [Required] public string refresh_token { get; set; } = String.Empty;
        [Required] public int expires_in { get; set; } 
    }
}
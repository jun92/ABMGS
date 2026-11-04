using System.ComponentModel.DataAnnotations;

namespace SyncnetPlatform.Authentication.GooglePlay
{
    public class GoogleTokenRequest
    {
        [Required] public string code { get; set; } = string.Empty;
        [Required] public string client_id { get; set; } = string.Empty;
        [Required] public string client_secret { get; set; } = string.Empty;
        [Required] public string redirect_uri { get; set; } = string.Empty;
        [Required] public string grant_type { get; set; } = string.Empty;
    }
}
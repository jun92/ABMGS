using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using SyncnetPlatform.Databases;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;

namespace SyncnetPlatform.Authentication.SyncnetAuthProvider;

public class SyncnetAuthenticationService(
    ILogger<SyncnetAuthenticationService> logger,
    IOptions<SyncnetAuthenticationOptions> options)
    : ISyncnetJwtAuthenticationService
{
    private readonly SyncnetAuthenticationOptions _options = options.Value;
    private readonly ILogger<SyncnetAuthenticationService> _logger = logger;


    public string IssueNewToken(string syncnetPlayerId, string idProvider)
    {
        SymmetricSecurityKey key = new(Encoding.UTF8.GetBytes(_options.SecretKey));
        SigningCredentials credentials = new(key, SecurityAlgorithms.HmacSha256);

        Claim[] claims =
        [
            new Claim(JwtRegisteredClaimNames.Sub, syncnetPlayerId),
            new Claim(JwtRegisteredClaimNames.Iss, _options.Issuer),
            new Claim(JwtRegisteredClaimNames.Aud, _options.Audience),
            new Claim(JwtRegisteredClaimNamesExt.Idp, idProvider)
        ];

        JwtSecurityToken newToken = new JwtSecurityToken(
            issuer: _options.Issuer,
            audience: _options.Audience,
            claims: claims,
            expires: DateTime.UtcNow.AddMinutes(_options.AccessTokenExpiresInMins),
            signingCredentials: credentials
            );
        return new JwtSecurityTokenHandler().WriteToken(newToken);
    }

}
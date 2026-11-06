using Google.Apis.Auth;
using Microsoft.AspNetCore.Components.Server;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using System;
using System.Collections.Generic;
using System.Diagnostics.Contracts;
using System.IdentityModel.Tokens.Jwt;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;

namespace SyncnetPlatform.Authentication.GooglePlay;

public class GooglePlayAuthenticationService(
    ILogger<GooglePlayAuthenticationService> logger,
    IHttpClientFactory httpClientFactory,
    IOptions<GoogleAuthenticationConfiguration> options)
    : IGooglePlayAuthenticationService
{
    private readonly GoogleAuthenticationConfiguration _googleAuthenticationOptions = options.Value;

    public async Task<string> Auth(string serverAuthCode)
    {
        logger.LogInformation("Auth initiated");
        return await HandleSeverAuthCode(serverAuthCode);
    }

    private async Task<string> HandleSeverAuthCode(string serverAuthCode )
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(serverAuthCode);

        using HttpClient http = httpClientFactory.CreateClient();

        HttpResponseMessage response = await http.PostAsJsonAsync(
            GoogleAuthenticationConst.TokenRequestUrl,
            new GoogleTokenRequest
            {
               ClientId = _googleAuthenticationOptions.ClientId,
               ClientSecret = _googleAuthenticationOptions.ClientSecret,
               Code = serverAuthCode,
               GrantType = GoogleAuthenticationConst.GrantType,
               RedirectUri = GoogleAuthenticationConst.RedirectUri
            }
            );
        response.EnsureSuccessStatusCode();

        GoogleTokenResponse? result = JsonSerializer.Deserialize<GoogleTokenResponse>(await response.Content.ReadAsStringAsync());
        return await ValidateGoogleJwt(result?.IdToken ?? "");
    }

    private async Task<string> ValidateGoogleJwt(string idToken)
    {
        ArgumentException.ThrowIfNullOrEmpty(idToken);
        GoogleAuthenticationConfiguration configuration = new ();
        GoogleJsonWebSignature.ValidationSettings settings = new ()
        {
            Audience = [configuration.ClientId],
        };
        GoogleJsonWebSignature.Payload payload = await GoogleJsonWebSignature.ValidateAsync(idToken, settings);
        return payload.Subject;
    }
}
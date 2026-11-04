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
    private readonly ILogger<GooglePlayAuthenticationService> _logger = logger;
    private readonly GoogleAuthenticationConfiguration _googleAuthenticationOptions = options.Value;

    public async Task<string> Auth(string serverAuthCode)
    {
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
               client_id = _googleAuthenticationOptions.ClientId,
               client_secret = _googleAuthenticationOptions.ClientSecret,
               code = serverAuthCode,
               grant_type = GoogleAuthenticationConst.GrantType,
               redirect_uri = GoogleAuthenticationConst.RedirectUri
            }
            );
        response.EnsureSuccessStatusCode();

        var result = JsonSerializer.Deserialize<GoogleTokenResponse>(await response.Content.ReadAsStringAsync());
        return await ValidateGoogleJwt(result?.id_token ?? "");
    }

    private async Task<string> ValidateGoogleJwt(string idToken)
    {
        ArgumentException.ThrowIfNullOrEmpty(idToken);
        GoogleAuthenticationConfiguration configuration = new GoogleAuthenticationConfiguration();
        var settings = new GoogleJsonWebSignature.ValidationSettings()
        {
            Audience = [configuration.ClientId],
        };
        var payload = await GoogleJsonWebSignature.ValidateAsync(idToken, settings);
        return payload.Subject;
    }
}
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Polly.CircuitBreaker;
using SyncnetPlatform.Authentication.GooglePlay;
using SyncnetPlatform.Authentication.SyncnetAuthProvider;
using System;
using System.Collections.Generic;
using System.Text;

namespace SyncnetPlatform.Controllers;

[ApiController]
[Produces("application/json")]
[Route("api")]
public class AuthController(
    ILogger<AuthController> logger,
    ISyncnetAuthenticationService authenticationService,
    ISyncnetJwtAuthenticationService syncnetJwtAuthenticationService)
    : ControllerBase
{
    private readonly ILogger<AuthController> _logger = logger;

    [HttpGet("healthy")]
    public IActionResult Heathy()
    {
        return Ok("healthy");
    }

    [HttpGet("auth/token/test/{playerId}")]

    public async Task<IActionResult> TestIssueToken([FromRoute] string playerId)
    {
        return Ok(syncnetJwtAuthenticationService.IssueNewToken(playerId, SupportedPlatformType.Guest.ToString()));
    }

    /// <summary>
    /// Issuing syncnet platform's own JWT token for further usage.
    /// </summary>
    /// <param name="platformType">google, guest, apple, steam</param>
    /// <param name="identifier">Google: serverAuthCode, Guest: randome generated string</param>
    /// <returns></returns>
    [HttpPost("auth/token/{platformType}/{identifier}")]
    public async Task<IActionResult> IssueToken([FromRoute] string platformType, [FromRoute] string identifier)
    {
        Guid syncnetPlatformId = Guid.Empty;

        if (Enum.TryParse(platformType, ignoreCase: true,  out SupportedPlatformType supportedPlatformType))
        {
            switch (supportedPlatformType)
            {
                case SupportedPlatformType.GooglePlay:
                    await authenticationService.GetPlayerIdByGooglePlayAuth(serverAuthCode: identifier);
                    break;
                case SupportedPlatformType.Apple:
                    break;
                case SupportedPlatformType.Steam:
                    break;
                case SupportedPlatformType.Guest:
                    syncnetPlatformId = await authenticationService.GetPlayerIdByGuest(identifier);
                    break;
                default:
                    return BadRequest($"unsupported platform type - {platformType} ");
            }
            return Ok(syncnetJwtAuthenticationService.IssueNewToken(syncnetPlatformId.ToString(), supportedPlatformType.ToString()));
        }
        else
        {
            return BadRequest($"unsupported platform type - {platformType} ");
        }
    }
}

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using PersonalOpsCenter.Api.Services.Auth.GuestSession;
using PersonalOpsCenter.Api.Services.Auth.GuestSession.Dtos;
using PersonalOpsCenter.Api.Services.Auth.GuestSession.Interfaces;

namespace PersonalOpsCenter.Api.Controllers;

[ApiController]
[Route("api/auth")]
public sealed class AuthController(IGuestAuthService guestAuthService) : ControllerBase
{
    [AllowAnonymous]
    [EnableRateLimiting(GuestRateLimit.PolicyName)]
    [HttpPost("guest")]
    [ProducesResponseType<GuestSessionTokenResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status429TooManyRequests)]
    public async Task<ActionResult<GuestSessionTokenResponse>> CreateGuestSessionAsync(
        CancellationToken cancellationToken)
    {
        var response = await guestAuthService.CreateSessionAsync(cancellationToken);
        return Ok(response);
    }
}

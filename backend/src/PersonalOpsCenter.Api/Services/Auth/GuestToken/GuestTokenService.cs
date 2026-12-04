using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using GuestSessionEntity = PersonalOpsCenter.Api.Data.Entities.GuestSessions.GuestSession;
using PersonalOpsCenter.Api.Services.Auth.GuestSession;
using PersonalOpsCenter.Api.Services.Auth.GuestToken.Interfaces;
using PersonalOpsCenter.Api.Services.Auth.GuestToken.Options;

namespace PersonalOpsCenter.Api.Services.Auth.GuestToken;

public sealed class GuestTokenService(IOptions<JwtOptions> jwtOptions) : IGuestTokenService
{
    public string CreateToken(GuestSessionEntity session)
    {
        var options = jwtOptions.Value;
        var signingKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(options.SigningKey));
        var credentials = new SigningCredentials(signingKey, SecurityAlgorithms.HmacSha256);
        var sessionId = session.Id.ToString("D");
        var claims = new[]
        {
            new Claim(ClaimTypes.Role, GuestAuthorization.Role),
            new Claim(ClaimTypes.NameIdentifier, sessionId),
            new Claim(GuestAuthorization.SessionIdClaim, sessionId),
            new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString("N"))
        };
        var token = new JwtSecurityToken(
            issuer: options.Issuer,
            audience: options.Audience,
            claims: claims,
            notBefore: session.CreatedAtUtc,
            expires: session.ExpiresAtUtc,
            signingCredentials: credentials);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}

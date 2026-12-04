using System.Security.Claims;
using System.Text;
using Microsoft.IdentityModel.Tokens;
using PersonalOpsCenter.Api.Services.Auth.GuestToken.Options;

namespace PersonalOpsCenter.Api.Services.Auth.GuestToken;

public static class JwtTokenValidationParameters
{
    public static TokenValidationParameters Create(JwtOptions options)
    {
        var signingKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(options.SigningKey));

        return new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = options.Issuer,
            ValidateAudience = true,
            ValidAudience = options.Audience,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = signingKey,
            ValidAlgorithms = [SecurityAlgorithms.HmacSha256],
            ValidateLifetime = true,
            RequireExpirationTime = true,
            ClockSkew = TimeSpan.Zero,
            RoleClaimType = ClaimTypes.Role,
            NameClaimType = ClaimTypes.NameIdentifier
        };
    }
}

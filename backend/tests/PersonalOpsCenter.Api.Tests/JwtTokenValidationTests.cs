using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.IdentityModel.Tokens;
using PersonalOpsCenter.Api.Services.Auth.GuestSession;
using PersonalOpsCenter.Api.Services.Auth.GuestToken;
using PersonalOpsCenter.Api.Services.Auth.GuestToken.Options;

namespace PersonalOpsCenter.Api.Tests;

public sealed class JwtTokenValidationTests
{
    private const string Issuer = "PersonalOpsCenter.Tests";
    private const string Audience = "PersonalOpsCenter.Tests.Client";
    private const string SigningKey = "test-signing-key-with-at-least-32-bytes";

    [Theory]
    [InlineData("expired")]
    [InlineData("signature")]
    [InlineData("issuer")]
    [InlineData("audience")]
    public void ValidateToken_RejectsInvalidOrExpiredToken(string invalidation)
    {
        var token = CreateToken(invalidation);
        var validationParameters = JwtTokenValidationParameters.Create(
            new JwtOptions
            {
                Issuer = Issuer,
                Audience = Audience,
                SigningKey = SigningKey
            });

        Assert.ThrowsAny<SecurityTokenException>(
            () => new JwtSecurityTokenHandler().ValidateToken(token, validationParameters, out _));
    }

    private static string CreateToken(string invalidation)
    {
        var now = DateTime.UtcNow;
        var issuer = invalidation == "issuer" ? "wrong-issuer" : Issuer;
        var audience = invalidation == "audience" ? "wrong-audience" : Audience;
        var key = invalidation == "signature" ? "wrong-signing-key-with-at-least-32-bytes" : SigningKey;
        var expires = invalidation == "expired" ? now.AddMinutes(-1) : now.AddMinutes(5);
        var credentials = new SigningCredentials(
            new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key)),
            SecurityAlgorithms.HmacSha256);
        var token = new JwtSecurityToken(
            issuer,
            audience,
            [new Claim(ClaimTypes.Role, GuestAuthorization.Role)],
            now.AddMinutes(-2),
            expires,
            credentials);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}

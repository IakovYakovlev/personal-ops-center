using System.IdentityModel.Tokens.Jwt;
using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Security.Claims;
using Microsoft.IdentityModel.Tokens;
using PersonalOpsCenter.Api.Services.Auth.GuestSession;
using PersonalOpsCenter.Api.Services.Auth.GuestSession.Dtos;
using PersonalOpsCenter.Api.Services.Auth.GuestToken;
using PersonalOpsCenter.Api.Services.Auth.GuestToken.Options;

namespace PersonalOpsCenter.Api.Tests;

public sealed class GuestSessionCreationTests : IClassFixture<GuestSessionApiFactory>
{
    private readonly GuestSessionApiFactory _factory;

    public GuestSessionCreationTests(GuestSessionApiFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task PostGuest_CreatesPersistedSessionAndSignedJwt()
    {
        using var client = _factory.CreateClient();

        var response = await client.PostAsync("/api/auth/guest", content: null);
        var payload = await response.Content.ReadFromJsonAsync<GuestSessionTokenResponse>();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.NotNull(payload);
        Assert.Equal("Bearer", payload.TokenType);
        Assert.Single(_factory.SessionRepository.Sessions);

        var session = _factory.SessionRepository.Sessions.Single();
        Assert.Equal(session.ExpiresAtUtc, payload.ExpiresAt);
        Assert.Equal(TimeSpan.FromMinutes(30), session.ExpiresAtUtc - session.CreatedAtUtc);

        var validationParameters = JwtTokenValidationParameters.Create(
            new JwtOptions
            {
                Issuer = "PersonalOpsCenter.Tests",
                Audience = "PersonalOpsCenter.Tests.Client",
                SigningKey = _factory.SigningKey
            });
        var principal = new JwtSecurityTokenHandler()
            .ValidateToken(payload.AccessToken, validationParameters, out var validatedToken);

        Assert.IsType<JwtSecurityToken>(validatedToken);
        Assert.Equal(GuestAuthorization.Role, principal.FindFirst(ClaimTypes.Role)?.Value);
        Assert.Equal(session.Id.ToString("D"), principal.FindFirst(GuestAuthorization.SessionIdClaim)?.Value);
        Assert.Equal(session.Id.ToString("D"), principal.FindFirst(ClaimTypes.NameIdentifier)?.Value);
    }

    [Fact]
    public async Task PostGuest_RateLimitsSessionCreationAndReturnsRetryAfter()
    {
        using var factory = new GuestSessionApiFactory();
        using var client = factory.CreateClient();

        for (var requestNumber = 1; requestNumber <= GuestRateLimit.PermitLimit; requestNumber++)
        {
            using var response = await client.PostAsync("/api/auth/guest", content: null);
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        }

        using var rejectedResponse = await client.PostAsync("/api/auth/guest", content: null);

        Assert.Equal(HttpStatusCode.TooManyRequests, rejectedResponse.StatusCode);
        Assert.True(rejectedResponse.Headers.TryGetValues("Retry-After", out var values));
        Assert.True(int.TryParse(values.Single(), NumberStyles.None, CultureInfo.InvariantCulture, out var retrySeconds));
        Assert.InRange(retrySeconds, 1, (int)GuestRateLimit.Window.TotalSeconds);
        Assert.Equal(GuestRateLimit.PermitLimit, factory.SessionRepository.Sessions.Count);
    }
}

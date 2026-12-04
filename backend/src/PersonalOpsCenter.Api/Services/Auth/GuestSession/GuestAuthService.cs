using PersonalOpsCenter.Api.Data.Repositories.GuestSessions;
using PersonalOpsCenter.Api.Services.Auth.GuestSession.Dtos;
using PersonalOpsCenter.Api.Services.Auth.GuestSession.Interfaces;
using PersonalOpsCenter.Api.Services.Auth.GuestToken.Interfaces;
using GuestSessionEntity = PersonalOpsCenter.Api.Data.Entities.GuestSessions.GuestSession;

namespace PersonalOpsCenter.Api.Services.Auth.GuestSession;

public sealed class GuestAuthService(
    IGuestSessionRepository guestSessionRepository,
    IGuestTokenService guestTokenService,
    TimeProvider timeProvider) : IGuestAuthService
{
    private static readonly TimeSpan SessionLifetime = TimeSpan.FromMinutes(30);

    public async Task<GuestSessionTokenResponse> CreateSessionAsync(CancellationToken cancellationToken)
    {
        var now = timeProvider.GetUtcNow().UtcDateTime;
        var createdAtUtc = DateTime.SpecifyKind(
            now.AddTicks(-(now.Ticks % TimeSpan.TicksPerSecond)),
            DateTimeKind.Utc);
        var expiresAtUtc = createdAtUtc.Add(SessionLifetime);
        var session = GuestSessionEntity.Create(createdAtUtc, expiresAtUtc);
        var token = guestTokenService.CreateToken(session);

        await guestSessionRepository.AddAsync(session, cancellationToken);

        return new GuestSessionTokenResponse(token, "Bearer", session.ExpiresAtUtc);
    }
}

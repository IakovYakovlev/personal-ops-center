using PersonalOpsCenter.Api.Services.Auth.GuestSession.Dtos;

namespace PersonalOpsCenter.Api.Services.Auth.GuestSession.Interfaces;

public interface IGuestAuthService
{
    Task<GuestSessionTokenResponse> CreateSessionAsync(CancellationToken cancellationToken);
}

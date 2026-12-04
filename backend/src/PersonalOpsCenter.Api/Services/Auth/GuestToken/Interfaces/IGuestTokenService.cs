using GuestSessionEntity = PersonalOpsCenter.Api.Data.Entities.GuestSessions.GuestSession;

namespace PersonalOpsCenter.Api.Services.Auth.GuestToken.Interfaces;

public interface IGuestTokenService
{
    string CreateToken(GuestSessionEntity session);
}

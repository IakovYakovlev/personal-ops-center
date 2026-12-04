using PersonalOpsCenter.Api.Data.Entities.GuestSessions;

namespace PersonalOpsCenter.Api.Data.Repositories.GuestSessions;

public interface IGuestSessionRepository
{
    Task AddAsync(GuestSession session, CancellationToken cancellationToken);

    Task<int> DeleteExpiredBatchAsync(DateTime utcNow, int batchSize, CancellationToken cancellationToken);
}

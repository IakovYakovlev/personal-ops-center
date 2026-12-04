using Microsoft.EntityFrameworkCore;
using PersonalOpsCenter.Api.Data.Entities.GuestSessions;

namespace PersonalOpsCenter.Api.Data.Repositories.GuestSessions;

public sealed class GuestSessionRepository(ApplicationDbContext dbContext) : IGuestSessionRepository
{
    public async Task AddAsync(GuestSession session, CancellationToken cancellationToken)
    {
        await dbContext.GuestSessions.AddAsync(session, cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<int> DeleteExpiredBatchAsync(
        DateTime utcNow,
        int batchSize,
        CancellationToken cancellationToken)
    {
        if (utcNow.Kind != DateTimeKind.Utc)
        {
            throw new ArgumentException("Cleanup time must be UTC.", nameof(utcNow));
        }

        if (batchSize <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(batchSize), "Batch size must be greater than zero.");
        }

        var expiredSessionIds = await dbContext.GuestSessions
            .AsNoTracking()
            .Where(session => session.ExpiresAtUtc <= utcNow)
            .OrderBy(session => session.ExpiresAtUtc)
            .Select(session => session.Id)
            .Take(batchSize)
            .ToArrayAsync(cancellationToken);

        if (expiredSessionIds.Length == 0)
        {
            return 0;
        }

        return await dbContext.GuestSessions
            .Where(session => expiredSessionIds.Contains(session.Id) && session.ExpiresAtUtc <= utcNow)
            .ExecuteDeleteAsync(cancellationToken);
    }
}

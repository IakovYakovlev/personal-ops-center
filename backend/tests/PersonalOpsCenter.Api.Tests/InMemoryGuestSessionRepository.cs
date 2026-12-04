using System.Collections.Concurrent;
using PersonalOpsCenter.Api.Data.Entities.GuestSessions;
using PersonalOpsCenter.Api.Data.Repositories.GuestSessions;

namespace PersonalOpsCenter.Api.Tests;

public sealed class InMemoryGuestSessionRepository : IGuestSessionRepository
{
    private readonly ConcurrentDictionary<Guid, GuestSession> _sessions = new();

    public IReadOnlyCollection<GuestSession> Sessions => _sessions.Values.ToArray();

    public Task AddAsync(GuestSession session, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (!_sessions.TryAdd(session.Id, session))
        {
            throw new InvalidOperationException("The guest session already exists.");
        }

        return Task.CompletedTask;
    }

    public Task<int> DeleteExpiredBatchAsync(DateTime utcNow, int batchSize, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var expiredSessions = _sessions.Values
            .Where(session => session.ExpiresAtUtc <= utcNow)
            .OrderBy(session => session.ExpiresAtUtc)
            .Take(batchSize);
        var deletedCount = 0;

        foreach (var session in expiredSessions)
        {
            if (_sessions.TryRemove(session.Id, out _))
            {
                deletedCount++;
            }
        }

        return Task.FromResult(deletedCount);
    }
}

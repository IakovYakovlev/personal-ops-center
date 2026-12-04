using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using PersonalOpsCenter.Api.Data;
using PersonalOpsCenter.Api.Data.Entities.GuestSessions;
using PersonalOpsCenter.Api.Data.Repositories.GuestSessions;

namespace PersonalOpsCenter.Api.Tests;

public sealed class GuestSessionRepositoryTests
{
    [Fact]
    public async Task DeleteExpiredBatch_DeletesOnlyExpiredSessionsWithinBatchLimit()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseSqlite(connection)
            .Options;
        await using var dbContext = new ApplicationDbContext(options);
        await dbContext.Database.EnsureCreatedAsync();

        var repository = new GuestSessionRepository(dbContext);
        var utcNow = DateTime.UtcNow;
        var expiredSessions = Enumerable.Range(1, 3)
            .Select(index => GuestSession.Create(
                utcNow.AddMinutes(-60 - index),
                utcNow.AddMinutes(-30 - index)))
            .ToArray();
        var activeSession = GuestSession.Create(utcNow.AddMinutes(-1), utcNow.AddMinutes(29));

        foreach (var session in expiredSessions.Append(activeSession))
        {
            await repository.AddAsync(session, CancellationToken.None);
        }

        var firstBatchCount = await repository.DeleteExpiredBatchAsync(utcNow, batchSize: 2, CancellationToken.None);
        var remainingAfterFirstBatch = await dbContext.GuestSessions
            .AsNoTracking()
            .OrderBy(session => session.ExpiresAtUtc)
            .ToArrayAsync();
        var secondBatchCount = await repository.DeleteExpiredBatchAsync(utcNow, batchSize: 2, CancellationToken.None);

        Assert.Equal(2, firstBatchCount);
        Assert.Equal(2, remainingAfterFirstBatch.Length);
        Assert.Contains(remainingAfterFirstBatch, session => session.Id == activeSession.Id);
        Assert.Equal(1, secondBatchCount);
        Assert.Equal(1, await dbContext.GuestSessions.CountAsync());
    }
}

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using PersonalOpsCenter.Api.Data.Repositories.GuestSessions;

namespace PersonalOpsCenter.Api.Services.Auth.GuestSession;

public sealed class GuestSessionCleanupService(
    IServiceScopeFactory serviceScopeFactory,
    TimeProvider timeProvider,
    ILogger<GuestSessionCleanupService> logger) : BackgroundService
{
    private static readonly TimeSpan CleanupInterval = TimeSpan.FromMinutes(1);
    private const int BatchSize = 100;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(CleanupInterval);

        try
        {
            while (await timer.WaitForNextTickAsync(stoppingToken))
            {
                try
                {
                    await using var scope = serviceScopeFactory.CreateAsyncScope();
                    var repository = scope.ServiceProvider.GetRequiredService<IGuestSessionRepository>();
                    var utcNow = timeProvider.GetUtcNow().UtcDateTime;
                    var deletedCount = await repository.DeleteExpiredBatchAsync(utcNow, BatchSize, stoppingToken);

                    if (deletedCount > 0)
                    {
                        logger.LogInformation("Removed {GuestSessionCount} expired guest sessions.", deletedCount);
                    }
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    return;
                }
                catch (Exception exception)
                {
                    logger.LogError(exception, "Guest session cleanup failed; it will retry on the next interval.");
                }
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
        }
    }
}

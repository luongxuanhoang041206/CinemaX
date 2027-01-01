using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using ScaffoldedDbContext = BookingTicket.Infrastructure.Persistence.Scaffolded.AppDbContext;

namespace BookingTicket.Infrastructure.BackgroundJobs;

public sealed class ExpiredRevokedTokenCleanupService(
    IServiceScopeFactory scopeFactory,
    ILogger<ExpiredRevokedTokenCleanupService> logger) : BackgroundService
{
    private static readonly TimeSpan Interval = TimeSpan.FromHours(1);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(Interval);

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                using var scope = scopeFactory.CreateScope();
                var db = scope.ServiceProvider.GetRequiredService<ScaffoldedDbContext>();

                var deletedCount = await db.RevokedAccessTokens
                    .Where(t => t.ExpiresAtUtc <= DateTime.UtcNow)
                    .ExecuteDeleteAsync(stoppingToken);

                if (deletedCount > 0)
                    logger.LogInformation(
                        "Deleted {Count} expired revoked token records.", deletedCount);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Revoked token cleanup failed.");
            }

            await timer.WaitForNextTickAsync(stoppingToken);
        }
    }
}

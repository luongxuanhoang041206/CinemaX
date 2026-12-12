using BookingTicket.Application.Abstractions.Persistence;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace BookingTicket.Infrastructure.BackgroundJobs;

public sealed class ExpiredBookingCleanupService(
    IServiceScopeFactory scopeFactory,
    ILogger<ExpiredBookingCleanupService> logger) : BackgroundService
{
    private static readonly TimeSpan Interval = TimeSpan.FromMinutes(1);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(Interval);

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                using var scope = scopeFactory.CreateScope();
                var repository = scope.ServiceProvider
                    .GetRequiredService<IBookingRepository>();

                var expiredCount = await repository.ExpirePendingAsync(
                    DateTime.UtcNow,
                    stoppingToken);

                if (expiredCount > 0)
                    logger.LogInformation(
                        "Expired {Count} pending bookings.", expiredCount);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Booking expiry cleanup failed.");
            }

            await timer.WaitForNextTickAsync(stoppingToken);
        }
    }
}
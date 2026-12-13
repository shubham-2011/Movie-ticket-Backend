using dotnet_movie_api.Databace;
using Microsoft.EntityFrameworkCore;

namespace dotnet_movie_api.Services
{
    public class SeatHoldCleanupService : BackgroundService
    {
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly ILogger<SeatHoldCleanupService> _logger;

        public SeatHoldCleanupService(
            IServiceScopeFactory scopeFactory,
            ILogger<SeatHoldCleanupService> logger)
        {
            _scopeFactory = scopeFactory;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    await using var scope = _scopeFactory.CreateAsyncScope();
                    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
                    var expired = await db.SeatHolds
                        .Where(hold => hold.ExpiresAt <= DateTime.UtcNow)
                        .ToListAsync(stoppingToken);
                    if (expired.Count > 0)
                    {
                        db.SeatHolds.RemoveRange(expired);
                        await db.SaveChangesAsync(stoppingToken);
                    }
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    break;
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Failed to clean expired seat holds.");
                }

                await Task.Delay(TimeSpan.FromSeconds(30), stoppingToken);
            }
        }
    }
}

using Dapper;
using Dispatch.Worker.RideMatches.Enums;
using Dispatch.Worker.RideMatches.Services;
using RideHailing.BuildingBlocks.Data.Interfaces;

namespace Dispatch.Worker.Workers
{
    // worker searches for outdated RideMatches
    // 3 rules
    // get expired ridematches where deadline is passed and status is Searching or Offered
    // 
    public sealed class MatchProgressWorker : BackgroundService
    {
        private readonly IDbConnectionFactory _connectionFactory;
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly ILogger<MatchProgressWorker> _logger;

        public MatchProgressWorker(
            IDbConnectionFactory connectionFactory,
            IServiceScopeFactory scopeFactory, 
            ILogger<MatchProgressWorker> logger)
        {
            _connectionFactory = connectionFactory;
            _scopeFactory = scopeFactory;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            using var timer = new PeriodicTimer(TimeSpan.FromSeconds(1));

            while (await timer.WaitForNextTickAsync(stoppingToken))
            {
                _logger.LogInformation("Running Match timeout worker");
                try
                {
                    await FailPastDeadlineAsync(stoppingToken);
                    await ExpireOffersAsync(stoppingToken);
                    await RetryStuckSearchingAsync(stoppingToken);
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    _logger.LogError(ex, "Match timeout sweep failed, will retry");
                }
            }
        }

        // select expired RideMatches, call matchFailer per ride
        private async Task FailPastDeadlineAsync(CancellationToken ct)
        {
            IReadOnlyList<Guid> expired;
            await using (var conn = _connectionFactory.CreateConnection())
            {
                expired = (await conn.QueryAsync<Guid>($"""
                            SELECT TOP (100) RideId FROM dbo.RideMatches
                            WHERE Status IN ('{nameof(RideMatchStatus.Searching)}', '{nameof(RideMatchStatus.Offered)}')
                              AND Deadline <= SYSUTCDATETIME()
                            """)).ToList();
            }
            foreach (var rideId in expired)
            {
                await using var scope = _scopeFactory.CreateAsyncScope();
                await scope.ServiceProvider.GetRequiredService<MatchFailer>().FailAsync(rideId, "Deadline passed", ct);
            }
        }

        private async Task ExpireOffersAsync(CancellationToken ct)
        {
            
        }

        private async Task RetryStuckSearchingAsync(CancellationToken ct)
        {
            
        }
    }
}

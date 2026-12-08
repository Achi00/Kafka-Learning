using Dapper;
using Dispatch.Worker.RideMatches.Enums;
using Dispatch.Worker.RideMatches.Repositories;
using Dispatch.Worker.Services;
using RideHailing.BuildingBlocks.Data.Interfaces;

namespace Dispatch.Worker.Workers
{
    // worker searches for outdated RideMatches and makes as expired
    public sealed class MatchTimeoutWorker : BackgroundService
    {
        private readonly IDbConnectionFactory _connectionFactory;
        private readonly RideMatchRepository _matchRepository;
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly ILogger<MatchTimeoutWorker> _logger;

        public MatchTimeoutWorker(
            IDbConnectionFactory connectionFactory,
            RideMatchRepository matchRepository,
            IServiceScopeFactory scopeFactory, 
            ILogger<MatchTimeoutWorker> logger)
        {
            _connectionFactory = connectionFactory;
            _matchRepository = matchRepository;
            _scopeFactory = scopeFactory;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            using var timer = new PeriodicTimer(TimeSpan.FromSeconds(1));

            while (await timer.WaitForNextTickAsync(stoppingToken))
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
                    await scope.ServiceProvider.GetRequiredService<MatchFailer>().FailAsync(rideId, "Deadline passed", stoppingToken);
                }
            }
        }
    }
}

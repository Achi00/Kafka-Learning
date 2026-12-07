using Dispatch.Worker.RideMatches.Repositories;
using RideHailing.BuildingBlocks.Data.Interfaces;

namespace Dispatch.Worker.Workers
{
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
            }
        }
    }
}

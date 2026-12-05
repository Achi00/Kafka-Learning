using StackExchange.Redis;

namespace LocationService.Workers
{
    // checks in redis if driver id was staled for too long, will not suggest dispatcher those drivers
    public sealed class StaleDriverSweeper : BackgroundService
    {
        private const string RedisKeys = "drivers:lastseen";
        private readonly IConnectionMultiplexer _redis;
        private readonly ILogger<StaleDriverSweeper> _logger;

        // in future will be adding heartbeat from client to check if driver is still online
        private static readonly TimeSpan Interval = TimeSpan.FromSeconds(10);
        private static readonly TimeSpan OfflineAfter = TimeSpan.FromSeconds(30);

        public StaleDriverSweeper(IConnectionMultiplexer redis, ILogger<StaleDriverSweeper> logger)
        {
            _redis = redis;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            using var timer = new PeriodicTimer(Interval);

            var db = _redis.GetDatabase();

            while (await timer.WaitForNextTickAsync(stoppingToken))
            {

                var cutoff = DateTimeOffset.UtcNow.Subtract(OfflineAfter).ToUnixTimeSeconds();
            }
        }
    }
}

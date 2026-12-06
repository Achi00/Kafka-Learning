using RideHailing.Contracts.Redis;
using StackExchange.Redis;

namespace LocationService.Workers
{
    // checks in redis if driver id was staled for too long, will not suggest dispatcher those drivers
    public sealed class StaleDriverSweeper : BackgroundService
    {
        private readonly IConnectionMultiplexer _redis;
        private readonly IDatabase _db;
        private readonly ILogger<StaleDriverSweeper> _logger;

        // in future will be adding heartbeat from client to check if driver is still online
        private static readonly TimeSpan Interval = TimeSpan.FromSeconds(10);
        private static readonly TimeSpan OfflineAfter = TimeSpan.FromSeconds(30);

        public StaleDriverSweeper(IConnectionMultiplexer redis, ILogger<StaleDriverSweeper> logger)
        {
            _redis = redis;
            _logger = logger;
            _db = _redis.GetDatabase();
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            using var timer = new PeriodicTimer(Interval);

            var db = _redis.GetDatabase();

            while (await timer.WaitForNextTickAsync(stoppingToken))
            {

                var cutoff = DateTimeOffset.UtcNow.Subtract(OfflineAfter).ToUnixTimeSeconds();
                // stored and scored by hash value, minimum value is unlimited. returns all less then cutoff value
                var stale = await _db.SortedSetRangeByScoreAsync(DriverIndexKeys.LastSeen, double.NegativeInfinity, cutoff);

                // no stale drivers
                if (stale.Length == 0)
                {
                    continue;
                }

                // else remove driver
                await _db.SortedSetRemoveAsync(DriverIndexKeys.Available, stale);
                await _db.SortedSetRemoveAsync(DriverIndexKeys.LastSeen, stale);

                _logger.LogInformation("Removed {Count} offline drivers: {Drivers}", stale.Length, string.Join(", ", stale));
            }
        }
    }
}

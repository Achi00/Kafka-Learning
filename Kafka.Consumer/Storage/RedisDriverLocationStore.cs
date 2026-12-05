using RideHailing.Contracts.Setup;
using StackExchange.Redis;

namespace LocationService.Storege
{
    public sealed class RedisDriverLocationStore : IDriverLocationStore
    {
        private readonly IConnectionMultiplexer _redis;
        private readonly IDatabase _db;
        private const string AvailableKey = "drivers:available";
        private const string LastSeenKey = "drivers:lastseen";
        // idempotency check
        private readonly Dictionary<string, DriverLocation> _latest = new();
        // check stale drivers, who has not returned signal for N amount of time
        private static readonly TimeSpan LastSeenWriteInterval = TimeSpan.FromSeconds(5);
        private readonly Dictionary<string, DateTime> _lastSeenWritten = new();

        public RedisDriverLocationStore(IConnectionMultiplexer redis)
        {
            _redis = redis;
            _db = _redis.GetDatabase();
        }
        public async Task<ApplyResult> TryApplyAsync(DriverLocation incoming)
        {
            await TouchLastSeenAsync(incoming.DriverId);

            if (!_latest.TryGetValue(incoming.DriverId, out var current) || incoming.Timestamp > current.Timestamp)
            {
                _latest[incoming.DriverId] = incoming;

                // using redis geo, updates existing location of driver if exists
                await _db.GeoAddAsync(AvailableKey, new GeoEntry(incoming.Lng, incoming.Lat, incoming.DriverId));
                return ApplyResult.Applied;
            }

            if (current.EventId == incoming.EventId)
            {
                return ApplyResult.Duplicate;
            }

            return ApplyResult.Stale;
        }

        private async Task TouchLastSeenAsync(string driverId)
        {
            var now = DateTime.UtcNow;
            if (_lastSeenWritten.TryGetValue(driverId, out var last) && now - last < LastSeenWriteInterval)
            {
                // written recently enough
                return;
            }

            // stores in drivers:lastseen as sorted
            await _db.SortedSetAddAsync(LastSeenKey, driverId, new DateTimeOffset(now).ToUnixTimeSeconds());
            _lastSeenWritten[driverId] = now;
        }
    }
}

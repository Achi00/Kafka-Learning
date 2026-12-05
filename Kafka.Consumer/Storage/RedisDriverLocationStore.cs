using RideHailing.Contracts.Setup;
using StackExchange.Redis;

namespace LocationService.Storege
{
    public sealed class RedisDriverLocationStore : IDriverLocationStore
    {
        private readonly IConnectionMultiplexer _redis;
        private const string AvailableKey = "drivers:available";
        // idempotency check
        private readonly Dictionary<string, DriverLocation> _latest = new();
        private readonly IDatabase _db;

        public RedisDriverLocationStore(IConnectionMultiplexer redis)
        {
            _redis = redis;
            _db = _redis.GetDatabase();
        }
        public async Task<ApplyResult> TryApplyAsync(DriverLocation incoming)
        {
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
    }
}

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
        public ApplyResult TryApply(DriverLocation incoming)
        {
            throw new NotImplementedException();
        }
    }
}

using StackExchange.Redis;

namespace Dispatch.Worker.Reservations
{
    // controls reservation of driver in redis based on TTL in seconds
    public sealed class DriverReservations
    {
        private readonly IDatabase _db;

        public DriverReservations(IConnectionMultiplexer redis)
        {
            _db = redis.GetDatabase();
        }

        // lua scrips to make 2 different check atomic in redis
        private const string ReserveIfNotBusyScript = """
            -- 
            if redis.call('EXISTS', KEYS[1]) == 1 then
                return 0
            end
            -- reseved
            if redis.call('SET', KEYS[2], ARGV[1], 'NX', 'PX', ARGV[2]) then
                return 1
            end
            return 0  
            """;

        // keys
        private static string OfferKey(string driverId) => $"driver:{driverId}:offer";
        private static string BusyKey(string driverId) => $"driver:{driverId}:busy";

        // reserver ride based on offer ride state, only if driver is not busy, chack atomicly
        public async Task<bool> TryReserveAsync(string driverId, Guid rideId, TimeSpan ttl)
        {
            var result = await _db.ScriptEvaluateAsync(ReserveIfNotBusyScript,
                keys: [BusyKey(driverId), OfferKey(driverId)],
                values: [rideId.ToString(), (long)ttl.TotalMilliseconds]);
            return (int)result == 1;
        }

        // check if driver is busy
        public async Task<bool> IsBusyAsync(string driverId)
        {
            return await _db.KeyExistsAsync(BusyKey(driverId));
        }

        // deletes driver reservation key, passes :offer
        public Task ReleaseAsync(string driverId, Guid rideId) => DeleteIfEqualAsync(OfferKey(driverId), rideId);
        // deletes driver busy key, passes :busy
        public Task ClearBusyAsync(string driverId, Guid rideId) => DeleteIfEqualAsync(BusyKey(driverId), rideId);

        // helper, acts base on key subfix
        private async Task DeleteIfEqualAsync(string key, Guid rideId)
        {
            var transaction = _db.CreateTransaction();
            transaction.AddCondition(Condition.StringEqual(key, rideId.ToString()));
            _ = transaction.KeyDeleteAsync(key);
            await transaction.ExecuteAsync();
        }

    }
}

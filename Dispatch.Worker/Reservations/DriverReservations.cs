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

        // keys
        private static string OfferKey(string driverId) => $"driver:{driverId}:offer";
        private static string BusyKey(string driverId) => $"driver:{driverId}:busy";

        // reserver ride based on offer ride state
        public Task<bool> TryReserveAsync(string driverId, Guid rideId, TimeSpan ttl) =>
            _db.StringSetAsync(OfferKey(driverId), rideId.ToString(), ttl, When.NotExists);

        // reserves driver status as busy, because driver accepted ride offer
        public async Task MarkBusyAsync(string driverId, Guid rideId)
        {
            await _db.StringSetAsync(BusyKey(driverId), rideId.ToString());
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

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

        // deletes driver reservation key
        public async Task ReleaseAsync(string driverId, Guid rideId)
        {
            var transaction = _db.CreateTransaction();
            transaction.AddCondition(Condition.StringEqual(OfferKey(driverId), rideId.ToString()));
            _ = transaction.KeyDeleteAsync(OfferKey(driverId));
            await transaction.ExecuteAsync();
        }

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
    }
}

using StackExchange.Redis;

namespace Dispatch.Worker.Reservations
{
    // controls reservation of driver in redis
    public sealed class DriverReservations
    {
        private readonly IDatabase _db;

        public DriverReservations(IConnectionMultiplexer redis)
        {
            _db = redis.GetDatabase();
        }

        private static string Key(string driverId) => $"driver:{driverId}:offer";

        public Task<bool> TryReserveAsync(string driverId, Guid rideId, TimeSpan ttl) =>
            _db.StringSetAsync(Key(driverId), rideId.ToString(), ttl, When.NotExists);

        public async Task ReleaseAsync(string driverId, Guid rideId)
        {
            var transaction = _db.CreateTransaction();
            transaction.AddCondition(Condition.StringEqual(Key(driverId), rideId.ToString()));
            _ = transaction.KeyDeleteAsync(Key(driverId));
            await transaction.ExecuteAsync();
        }
    }
}

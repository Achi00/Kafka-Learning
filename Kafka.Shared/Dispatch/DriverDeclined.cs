namespace RideHailing.Contracts.Dispatch
{
    public sealed record DriverDeclined(Guid EventId, Guid rideId, string driverId, DateTimeOffset utcNow);
}

namespace RideHailing.Contracts.Dispatch
{
    public sealed record DriverAssigned(Guid EventId, Guid rideId, string driverId, DateTimeOffset utcNow);
}

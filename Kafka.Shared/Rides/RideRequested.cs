namespace RideHailing.Contracts.Setup.Rides
{
    public sealed record RideRequested(Guid EventId, Guid RideId, string RiderId, double PickupLat, double PickupLng, DateTimeOffset RequestedAt);
}

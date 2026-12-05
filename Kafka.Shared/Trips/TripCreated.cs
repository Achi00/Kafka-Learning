namespace RideHailing.Contracts.Trips
{
    public sealed record TripCreated(Guid EventId, Guid RideId, string RiderId, double PickupLat, double PickupLng, int Version, DateTimeOffset CreatedAt);
}

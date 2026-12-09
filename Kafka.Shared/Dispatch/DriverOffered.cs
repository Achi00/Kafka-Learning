namespace RideHailing.Contracts.Dispatch
{
    public sealed record DriverOffered(Guid EventId, Guid RideId, string DriverId, double PickupLat, double PickupLng, DateTimeOffset ExpiresAt);
}

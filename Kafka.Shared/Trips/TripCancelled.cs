namespace RideHailing.Contracts.Trips
{
    public sealed record TripCancelled(Guid EventId, Guid RideId, int Version, DateTimeOffset CancelledAt);
}

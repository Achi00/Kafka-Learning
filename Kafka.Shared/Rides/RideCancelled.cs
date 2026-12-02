namespace RideHailing.Contracts.Rides
{
    public sealed record RideCancelled(Guid EventId, Guid RideId, string RiderId, DateTimeOffset CancelledAt);
}

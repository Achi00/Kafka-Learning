namespace Dispatch.Worker.RideMatches.Model
{
    public sealed record OfferWithdrawn(Guid EventId, Guid RideId, string DriverId, string Reason, DateTimeOffset WithdrawnAt);
}

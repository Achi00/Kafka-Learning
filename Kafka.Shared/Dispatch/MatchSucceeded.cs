namespace RideHailing.Contracts.Dispatch
{
    public sealed record MatchSucceeded(Guid EventId, Guid RideId, DateTimeOffset SucceededAt);
}

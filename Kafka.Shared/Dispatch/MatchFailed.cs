namespace RideHailing.Contracts.Dispatch
{
    public sealed record MatchFailed(Guid EventId, Guid RideId, string Reason, DateTimeOffset FailedAt);
}

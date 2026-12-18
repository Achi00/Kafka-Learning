namespace RideHailing.Contracts.Dispatch
{
    public sealed record DriverUnassigned(Guid EventId, Guid RideId, string DriverId, string Reason, DateTimeOffset UnassignedAt);
}

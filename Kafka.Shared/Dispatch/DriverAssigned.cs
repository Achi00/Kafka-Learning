namespace RideHailing.Contracts.Dispatch
{
    public sealed record DriverAssigned(Guid EventId, Guid RideId, string DriverId, DateTimeOffset AssignedAt);
}

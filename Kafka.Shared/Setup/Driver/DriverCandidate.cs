namespace RideHailing.Contracts.Setup.Driver
{
    // Dispatch's own terms: no gRPC types
    public sealed record DriverCandidate(string DriverId, double DistanceKm);
}

using RideHailing.Contracts.Setup;

namespace LocationService.Storege
{
    public interface IDriverLocationStore
    {
        Task<ApplyResult> TryApply(DriverLocation incoming);
    }

    // state of message type: DriverLocation
    public enum ApplyResult { Applied, Duplicate, Stale }
}

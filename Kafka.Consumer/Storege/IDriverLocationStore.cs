using RideHailing.Contracts.Setup;

namespace LocationService.Storege
{
    public interface IDriverLocationStore
    {
        Task<ApplyResult> TryApplyAsync(DriverLocation incoming);
    }

    // state of message type: DriverLocation
    public enum ApplyResult { Applied, Duplicate, Stale }
}

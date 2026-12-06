using RideHailing.Contracts.Locations;
using RideHailing.Contracts.Trips;

namespace Dispatch.Worker.Trips.Handlers
{
    // handles reads and logs, no need to process message here
    public sealed class TripCreatedHandler
    {
        private readonly DriverLocator.DriverLocatorClient _locator;
        private readonly ILogger<TripCreatedHandler> _logger;

        public TripCreatedHandler(DriverLocator.DriverLocatorClient locator, ILogger<TripCreatedHandler> logger)
        {
            _locator = locator;
            _logger = logger;
        }

        public async Task HandleAsync(TripCreated evt, CancellationToken ct)
        {
            var response = await _locator.FindNearbyDriversAsync(new NearbyDriversRequest
            {
                Lat = evt.PickupLat,
                Lng = evt.PickupLng,
                RadiusKm = 3,
                Limit = 5
            },
            // for grpc to not wait infinitly if location service hangs or not respondes
            deadline: DateTime.UtcNow.AddSeconds(2),
            cancellationToken: ct);

            if (response.Drivers.Count == 0)
            {
                _logger.LogWarning("Trip {RideId}: no drivers within 3 km", evt.RideId);
                return;
            }

            _logger.LogInformation("Trip {RideId}: {Count} candidates: {Drivers}",
                evt.RideId, response.Drivers.Count,
                string.Join(", ", response.Drivers.Select(d => $"{d.DriverId} ({d.DistanceKm:F2} km)")));
        }
    }
}

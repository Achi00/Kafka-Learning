using Grpc.Core;
using RideHailing.Contracts.Locations;
using StackExchange.Redis;

namespace LocationService.Services
{
    public sealed class DriverLocatorService : DriverLocator.DriverLocatorBase
    {
        private readonly IConnectionMultiplexer _redis;
        private const string AvailableKey = "drivers:available";

        public DriverLocatorService(IConnectionMultiplexer redis)
        {
            _redis = redis;
        }

        public override async Task<NearbyDriversResponse> FindNearbyDrivers(NearbyDriversRequest request, ServerCallContext context)
        {
            if (request.Lat is < -90 or > 90 || request.Lng is < -180 or > 180)
            {
                throw new RpcException(new Status(StatusCode.InvalidArgument, "Coordinates out of range."));
            }
            if (request.RadiusKm <= 0 || request.Limit <= 0)
            {
                throw new RpcException(new Status(StatusCode.InvalidArgument, "Radius and limit must be positive."));
            }
            // get from redis geo which is written by driver simulator
            var results = await _redis.GetDatabase().GeoSearchAsync(
                AvailableKey,
                longitude: request.Lng,
                latitude: request.Lat,
                shape: new GeoSearchCircle(request.RadiusKm, GeoUnit.Kilometers),
                count: request.Limit,
                order: Order.Ascending,
                options: GeoRadiusOptions.WithDistance);

            // construct and return nearby driver based on grpc contract
            var response = new NearbyDriversResponse();

            response.Drivers.AddRange(results.Select(r => new NearbyDriver
            {
                DriverId = r.Member.ToString(),
                DistanceKm = r.Distance ?? 0
            }));

            return response;
        }
    }
}

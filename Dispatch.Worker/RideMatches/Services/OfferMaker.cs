using Dispatch.Worker.RideMatches.Model;
using Dispatch.Worker.RideMatches.Repositories;
using RideHailing.BuildingBlocks.Data.Interfaces;
using RideHailing.BuildingBlocks.Outbox;
using RideHailing.Contracts.Locations;
using StackExchange.Redis;

namespace Dispatch.Worker.RideMatches.Services
{
    public sealed class OfferMaker
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly RideMatchRepository _rideMatchRepository;
        private readonly OfferAttemptRepository _offerAttemptRepository;
        private readonly DriverLocator.DriverLocatorClient _driverLocatorClient;
        private readonly IConnectionMultiplexer _redis;
        private readonly IDatabase _db;
        private readonly OutboxRepository _outboxRepository;
        private readonly MatchFailer _matchFailer;

        // hard set timeout of offer do driver
        private readonly TimeSpan OfferTimeout = TimeSpan.FromSeconds(15);

        public OfferMaker(
            IUnitOfWork unitOfWork,
            RideMatchRepository rideMatchRepository,
            DriverLocator.DriverLocatorClient driverLocatorClient,
            IConnectionMultiplexer redis,
            OutboxRepository outboxRepository,
            MatchFailer matchFailer,
            OfferAttemptRepository offerAttemptRepository)
        {
            _unitOfWork = unitOfWork;
            _rideMatchRepository = rideMatchRepository;
            _driverLocatorClient = driverLocatorClient;
            _redis = redis;
            _outboxRepository = outboxRepository;
            _matchFailer = matchFailer;
            _offerAttemptRepository = offerAttemptRepository;
            _db = _redis.GetDatabase();
        }

        public async Task MakeNextOfferAsync(Guid rideId,CancellationToken ct)
        {
            // check if ride match exists
            var rideMatch = await _rideMatchRepository.GetAsync(rideId);

            if (rideMatch is null)
            {
                return;
            }

            var request = new NearbyDriversRequest
            {
                Lat = rideMatch.PickupLat,
                Lng = rideMatch.PickupLng,
                RadiusKm = 3,
                Limit = 10
            };

            var triedDriverIds = await _offerAttemptRepository.GetTriedDriverIdsAsync(rideId);
            // call FindNearbyDrivers
            var response = await _driverLocatorClient.FindNearbyDriversAsync(request, deadline: DateTime.UtcNow.AddSeconds(2), cancellationToken: ct);

            // already sorted nearest-first; drop drivers this ride was offered to before
            var candidates = response.Drivers.Where(d => !triedDriverIds.Contains(d.DriverId));

            string? reservedDriverId = null;

            foreach (var candidate in candidates)
            {
                // create reservation in redis only if it not exists, like this we avoid sending multiple offers to single driver, avoiding race condition
                // NX PX redis command
                var resered = await _db.StringSetAsync(
                    key: $"driver:{candidate.DriverId}:offer",
                    value: rideId.ToString(),
                    expiry: OfferTimeout,
                    when: When.NotExists
                );

                if (resered)
                {
                    reservedDriverId = candidate.DriverId;
                    // stop if we send offer to one driver, by respose it is returned as closest one first
                    break;
                }
            }

            // try redis reserve on each candidate (SET NX PX) stop at first success
            //var key = $"driver:{response.}"
            //await _db.SetAddAsync(key, )
            // if no reserve -> MatchFailer("No drivers available") return

            // start transaction after grpc call to avoid row locking
            await _unitOfWork.BeginAsync(ct);

            // update match
            // INSERT OfferAttempts
            // insert outbox

            // commit
            // if anything in this transaction throws release reservation

        }
    }
}

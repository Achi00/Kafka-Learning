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
        private readonly OutboxRepository _outboxRepository;
        private readonly MatchFailer _matchFailer;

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
                Limit = 10
            };
            // call FindNearbyDrivers
            var response = await _driverLocatorClient.FindNearbyDriversAsync(request);

            //var newCandidates = new List<NearbyDriver>();
            var candidatesQueue = new PriorityQueue<NearbyDriver, double>();

            foreach (var driver in response.Drivers)
            {
                // if was not seen in ride match table, add as new candidate
                if (driver.DriverId != rideMatch.CurrentDriverId)
                {
                    //newCandidates.Add(driver);
                    candidatesQueue.Enqueue(driver, driver.DistanceKm);
                }
            }

            // try redis reserve on each candidate (SET NX PX) stop at first success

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

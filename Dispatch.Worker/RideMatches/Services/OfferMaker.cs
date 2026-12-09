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

        public async Task MakeNextOfferAsync(Guid rideId, CancellationToken ct)
        {
            await _unitOfWork.BeginAsync(ct);

            // check if this driver has already seen this offer or not
            
            //await _rideMatchRepository.AddAsync()
        }
    }
}

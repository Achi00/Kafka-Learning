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
            MatchFailer matchFailer)
        {
            _unitOfWork = unitOfWork;
            _rideMatchRepository = rideMatchRepository;
            _driverLocatorClient = driverLocatorClient;
            _redis = redis;
            _outboxRepository = outboxRepository;
            _matchFailer = matchFailer;
        }

        public async Task MakeNextOfferAsync(Guid rideId, CancellationToken ct)
        {
            await _unitOfWork.BeginAsync(ct);

            //await _rideMatchRepository.AddAsync()
        }
    }
}

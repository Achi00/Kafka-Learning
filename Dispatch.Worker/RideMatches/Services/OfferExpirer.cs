using Dispatch.Worker.RideMatches.Enums;
using Dispatch.Worker.RideMatches.Repositories;
using RideHailing.BuildingBlocks.Data.Interfaces;
using RideHailing.BuildingBlocks.Outbox;
using StackExchange.Redis;

namespace Dispatch.Worker.RideMatches.Services
{
    public sealed class OfferExpirer
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly RideMatchRepository _rideMatchRepository;
        private readonly OfferAttemptRepository _offerAttemptsRepository;
        private readonly IConnectionMultiplexer _redis;
        private readonly IDatabase _db;
        private readonly OutboxRepository _outboxRepository;

        public OfferExpirer(OutboxRepository outboxRepository, RideMatchRepository rideMatchRepository, IUnitOfWork unitOfWork, OfferAttemptRepository offerAttemptsRepository, IConnectionMultiplexer redis)
        {
            _outboxRepository = outboxRepository;
            _rideMatchRepository = rideMatchRepository;
            _unitOfWork = unitOfWork;
            _offerAttemptsRepository = offerAttemptsRepository;
            _redis = redis;
            _db = _redis.GetDatabase();
        }

        public async Task<bool> ExpireAsync(Guid rideId, CancellationToken ct)
        {
            await _unitOfWork.BeginAsync(ct);

            var driverId = await _rideMatchRepository.TryExpireOfferAsync(rideId);

            if (string.IsNullOrWhiteSpace(driverId))
            {
                return false;
            }

            // update outcome in offer attempt
            await _offerAttemptsRepository.SetOutcomeAsync(rideId, driverId, OfferOutcome.TimedOut);
            await _unitOfWork.CommitAsync(ct);

        }
    }
}

using Dispatch.Worker.RideMatches.Repositories;
using RideHailing.BuildingBlocks.Data.Interfaces;
using RideHailing.BuildingBlocks.Outbox;

namespace Dispatch.Worker.RideMatches.Services
{
    public sealed class OfferExpirer
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly RideMatchRepository _rideMatchRepository;
        private readonly OfferAttemptRepository _offerAttemptsRepository;
        private readonly OutboxRepository _outboxRepository;

        public OfferExpirer(OutboxRepository outboxRepository, RideMatchRepository rideMatchRepository, IUnitOfWork unitOfWork, OfferAttemptRepository offerAttemptsRepository)
        {
            _outboxRepository = outboxRepository;
            _rideMatchRepository = rideMatchRepository;
            _unitOfWork = unitOfWork;
            _offerAttemptsRepository = offerAttemptsRepository;
        }

        public async Task<bool> ExpireAsync(Guid rideId, CancellationToken ct)
        {
            await _unitOfWork.BeginAsync(ct);

            var driverId = await _rideMatchRepository.TryExpireOfferAsync(rideId);

            if (string.IsNullOrWhiteSpace(driverId))
            {
                return false;
            }

            await _offerAttemptsRepository.SetOutcomeAsync(rideId, driverId)
        }
    }
}

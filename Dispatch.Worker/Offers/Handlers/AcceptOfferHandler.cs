using Dispatch.Worker.Offers.Commands;
using Dispatch.Worker.RideMatches.Repositories;
using RideHailing.BuildingBlocks.Data.Interfaces;
using RideHailing.BuildingBlocks.Outbox;

namespace Dispatch.Worker.Offers.Handlers
{
    public class AcceptOfferHandler
    {
        private readonly IUnitOfWork _unitOfWork;

        private readonly RideMatchRepository _rideMatchRepository;

        private readonly OutboxRepository _outboxRepository;
        private readonly OfferAttemptRepository _offerAttemptRepository;
        public AcceptOfferHandler(IUnitOfWork unitOfWork, RideMatchRepository rideMatchRepository, OutboxRepository outboxRepository, OfferAttemptRepository offerAttemptRepository)
        {
            _unitOfWork = unitOfWork;
            _rideMatchRepository = rideMatchRepository;
            _outboxRepository = outboxRepository;
            _offerAttemptRepository = offerAttemptRepository;
        }

        public async Task<bool> HandleAsync(Guid rideId, AcceptOffer command, CancellationToken ct)
        {
            await _unitOfWork.BeginAsync(ct);

            var matched = await _rideMatchRepository.TryMatchDriverAsync(rideId, command.DriverId);

            if (matched)
            {
                // create event
                // publish to outbox
                // commit
                return true;
            }

            // if dont matched rollback
            return false;
        }
    }
}

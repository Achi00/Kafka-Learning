using Dispatch.Worker.Offers.Commands;
using Dispatch.Worker.Offers.Enums;
using Dispatch.Worker.RideMatches.Repositories;
using RideHailing.BuildingBlocks.Data.Interfaces;
using RideHailing.BuildingBlocks.Outbox;

namespace Dispatch.Worker.Offers.Handlers
{
    public sealed class DeclineOfferHandler
    {
        private readonly IUnitOfWork _unitOfWork;


        private readonly RideMatchRepository _rideMatchRepository;

        private readonly OutboxRepository _outboxRepository;
        private readonly OfferAttemptRepository _offerAttemptRepository;
        private readonly ILogger<DeclineOfferHandler> _logger;
        public DeclineOfferHandler(IUnitOfWork unitOfWork, RideMatchRepository rideMatchRepository, OutboxRepository outboxRepository, OfferAttemptRepository offerAttemptRepository, ILogger<DeclineOfferHandler> logger)
        {
            _unitOfWork = unitOfWork;
            _rideMatchRepository = rideMatchRepository;
            _outboxRepository = outboxRepository;
            _offerAttemptRepository = offerAttemptRepository;
            _logger = logger;
        }

        public async Task<OfferResponseResult> HandleAsync(Guid rideId, DeclineOffer command, CancellationToken ct)
        {
            await _unitOfWork.BeginAsync(ct);
        }
    }
}

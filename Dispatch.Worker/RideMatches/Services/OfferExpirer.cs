using Dispatch.Worker.RideMatches.Repositories;
using RideHailing.BuildingBlocks.Data.Interfaces;
using RideHailing.BuildingBlocks.Outbox;

namespace Dispatch.Worker.RideMatches.Services
{
    public sealed class OfferExpirer
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly RideMatchRepository _rideMatchRepository;
        private readonly OutboxRepository _outboxRepository;

        public OfferExpirer(OutboxRepository outboxRepository, RideMatchRepository rideMatchRepository, IUnitOfWork unitOfWork)
        {
            _outboxRepository = outboxRepository;
            _rideMatchRepository = rideMatchRepository;
            _unitOfWork = unitOfWork;
        }

        public async Task ExpireAsync(Guid rideId, CancellationToken ct)
        {
            await _unitOfWork.BeginAsync(ct);
        }
    }
}

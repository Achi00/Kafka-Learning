using RideHailing.BuildingBlocks.Data.Interfaces;
using RideHailing.BuildingBlocks.Outbox;
using Rides.Api.Rides.Commands;
using Rides.Api.Rides.Repositories;

namespace Rides.Api.Rides.Handlers
{
    public class CancelRideHandler
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly RideRepository _rideRepository;
        private readonly OutboxRepository _outboxRepository;

        public CancelRideHandler(IUnitOfWork unitOfWork, RideRepository rideRepository, OutboxRepository outboxRepository)
        {
            _outboxRepository = outboxRepository;
            _rideRepository = rideRepository;
            _unitOfWork = unitOfWork;
        }
        public async Task<Guid> HandleAsync(Guid rideId, CancellationToken ct)
        {
            await _unitOfWork.BeginAsync(ct);

            var riderId = await _rideRepository.TryCancelAsync(rideId);
        }
    }
}

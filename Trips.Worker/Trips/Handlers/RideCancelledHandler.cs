using RideHailing.BuildingBlocks.Data.Interfaces;
using RideHailing.BuildingBlocks.Inbox;
using RideHailing.BuildingBlocks.Outbox;
using RideHailing.Contracts.Rides;

namespace Trips.Worker.Trips.Handlers
{
    public sealed class RideCancelledHandler
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly InboxRepository _inboxRepository;
        private readonly OutboxRepository _outboxRepository;
        private readonly TripRepository _tripRepository;

        public RideCancelledHandler(IUnitOfWork unitOfWork, InboxRepository inboxRepository, OutboxRepository outboxRepository, TripRepository tripRepository)
        {
            _unitOfWork = unitOfWork;
            _inboxRepository = inboxRepository;
            _outboxRepository = outboxRepository;
            _tripRepository = tripRepository;
        }
        private const string Consumer = "trip-service.ride-cancelled";

        public async Task HandleAsync(Guid messageId, RideCancelled evt, CancellationToken ct)
        {
            await _unitOfWork.BeginAsync(ct);

            if (!await _inboxRepository.TryAddAsync(new InboxMessage(messageId, Consumer)))
            {
                // duplicate
                return;
            }

            var version = await _tripRepository.TryCancelAsync(evt.RideId);
        }
    }
}

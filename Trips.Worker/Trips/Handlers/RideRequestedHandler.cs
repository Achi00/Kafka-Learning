using RideHailing.BuildingBlocks.Data.Interfaces;
using RideHailing.BuildingBlocks.Inbox;
using RideHailing.Contracts.Rides;

namespace Trips.Worker.Trips.Handlers
{
    public sealed class RideRequestedHandler
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly InboxRepository _inboxRepository;
        private readonly TripRepository _tripRepository;
        private readonly ILogger<RideRequestedHandler> _logger;

        public RideRequestedHandler(IUnitOfWork unitOfWork, InboxRepository inboxRepository, TripRepository tripRepository, ILogger<RideRequestedHandler> logger)
        {
            _unitOfWork = unitOfWork;
            _inboxRepository = inboxRepository;
            _tripRepository = tripRepository;
            _logger = logger;
        }
        // consumer name is per handler with "." seperator
        private const string Consumer = "trip-service.ride-requested";

        public async Task HandleAsync(Guid messageId, RideRequested evt, CancellationToken ct)
        {
            await _unitOfWork.BeginAsync(ct);

            if (!await _inboxRepository.TryAddAsync(new InboxMessage(messageId, Consumer)))
            {
                _logger.LogInformation("Duplicate {MessageId} for ride {RideId}, skipping", messageId, evt.RideId);
                // scope disposal rolls the transaction back
                return;
            }

            await _tripRepository.CreateTripAsync(new Trip
            {
                RideId = evt.RideId,
                RiderId = evt.RiderId,
                PickupLat = evt.PickupLat,
                PickupLng = evt.PickupLng,
                Status = TripStatus.AwaitingDriver,
                RequestedAt = evt.RequestedAt.UtcDateTime,
                // version is counter for each trip, to track how many changes it has gone through, all starts as 1
                Version = 1
            });


            await _unitOfWork.CommitAsync(ct);

            _logger.LogInformation("Trip created for ride {RideId}", evt.RideId);
        }
    }
}

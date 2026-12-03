using RideHailing.BuildingBlocks.Data.Interfaces;
using RideHailing.BuildingBlocks.Inbox;
using RideHailing.BuildingBlocks.Outbox;
using RideHailing.Contracts.Rides;
using RideHailing.Contracts.Setup;
using System.Text.Json;

namespace Trips.Worker.Trips.Handlers
{
    public sealed class RideRequestedHandler
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly InboxRepository _inboxRepository;
        private readonly OutboxRepository _outboxRepository;
        private readonly TripRepository _tripRepository;
        private readonly ILogger<RideRequestedHandler> _logger;

        public RideRequestedHandler(
            IUnitOfWork unitOfWork,
            InboxRepository inboxRepository,
            OutboxRepository outboxRepository, 
            TripRepository tripRepository,
            ILogger<RideRequestedHandler> logger)
        {
            _unitOfWork = unitOfWork;
            _inboxRepository = inboxRepository;
            _outboxRepository = outboxRepository;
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

            var payload = JsonSerializer.Serialize(evt);

            await _outboxRepository.AddAsync(new OutboxMessage
            {
                MessageKey = evt.EventId.ToString(),
                Payload = payload,
                Topic = Topics.RideEvents,
                Type = nameof(RideRequested)
            });

            await _unitOfWork.CommitAsync(ct);

            _logger.LogInformation("Trip created for ride {RideId}", evt.RideId);
        }
    }
}

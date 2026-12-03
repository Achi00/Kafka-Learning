using RideHailing.BuildingBlocks.Data.Interfaces;
using RideHailing.BuildingBlocks.Inbox;
using RideHailing.BuildingBlocks.Outbox;
using RideHailing.Contracts.Rides;
using RideHailing.Contracts.Setup;
using RideHailing.Contracts.Trips;
using System.Text.Json;

namespace Trips.Worker.Trips.Handlers
{
    // small orcestrator
    // inbox checks if it have seen this message, small state mcahing checks if this change (cancellation) is allowed right now
    // outbox message TripCancelled
    public sealed class RideCancelledHandler
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly InboxRepository _inboxRepository;
        private readonly OutboxRepository _outboxRepository;
        private readonly TripRepository _tripRepository;
        private readonly ILogger<RideCancelledHandler> _logger;

        public RideCancelledHandler(
            IUnitOfWork unitOfWork, 
            InboxRepository inboxRepository, 
            OutboxRepository outboxRepository, 
            TripRepository tripRepository, 
            ILogger<RideCancelledHandler> logger)
        {
            _unitOfWork = unitOfWork;
            _inboxRepository = inboxRepository;
            _outboxRepository = outboxRepository;
            _tripRepository = tripRepository;
            _logger = logger;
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

            // cancellable only if ride status is "AwaitingDriver"
            var version = await _tripRepository.TryCancelAsync(evt.RideId);

            if (version is null)
            {
                _logger.LogInformation("Trip {RideId} not cancellable (already terminal), ignoring", evt.RideId);
                // keep inbox row, this message was handled
                await _unitOfWork.CommitAsync(ct);
                return;
            }

            var payload = JsonSerializer.Serialize(evt);

            var cancelled = new TripCancelled(Guid.NewGuid(), evt.RideId, version.Value, DateTimeOffset.UtcNow);

            await _outboxRepository.AddAsync(new OutboxMessage
            {
                MessageId = evt.EventId,
                Topic = Topics.TripEvents,
                MessageKey = evt.EventId.ToString(),
                Type = nameof(TripCancelled),
                Payload = payload
            });

            await _unitOfWork.CommitAsync(ct);
        }
    }
}

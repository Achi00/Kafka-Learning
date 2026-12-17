using RideHailing.BuildingBlocks.Data.Interfaces;
using RideHailing.BuildingBlocks.Inbox;
using RideHailing.BuildingBlocks.Outbox;
using RideHailing.Contracts.Dispatch;
using RideHailing.Contracts.Rides;
using Trips.Worker.Trips.Handlers.Interfaces;

namespace Trips.Worker.Trips.Handlers
{
    public sealed class DriverAssignedHandler : IEventHandler<DriverAssigned>
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly InboxRepository _inboxRepository;
        private readonly OutboxRepository _outboxRepository;
        private readonly TripRepository _tripRepository;
        private readonly ILogger<DriverAssignedHandler> _logger;

        public DriverAssignedHandler(IUnitOfWork unitOfWork, InboxRepository inboxRepository, OutboxRepository outboxRepository, TripRepository tripRepository, ILogger<DriverAssignedHandler> logger)
        {
            _unitOfWork = unitOfWork;
            _inboxRepository = inboxRepository;
            _outboxRepository = outboxRepository;
            _tripRepository = tripRepository;
            _logger = logger;
        }

        private const string Consumer = "trip-service.driver-assigned";

        public async Task HandleAsync(Guid messageId, DriverAssigned evt, CancellationToken ct)
        {
            await _unitOfWork.BeginAsync(ct);

            if (!await _inboxRepository.TryAddAsync(new InboxMessage(messageId, Consumer)))
            {
                // duplicate
                _logger.LogInformation("Duplicate {MessageId} for ride {RideId}, skipping", messageId, evt.RideId);
                return;
            }

            var version = await _tripRepository.TryAssignDriverAsync(evt.RideId, evt.DriverId);

            if (version is null)
            {
                _logger.LogInformation("Trip {RideId} not assignable (already assigned), ignoring", evt.RideId);
                // keep inbox row, this message was handled
                await _unitOfWork.CommitAsync(ct);
                return;
            }
        }
    }
}

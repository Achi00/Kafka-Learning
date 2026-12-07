using Confluent.Kafka;
using RideHailing.BuildingBlocks.Data.Interfaces;
using RideHailing.BuildingBlocks.Inbox;
using RideHailing.Contracts.Locations;
using RideHailing.Contracts.Trips;

namespace Dispatch.Worker.Trips.Handlers
{
    // handles reads and logs, no need to process message here
    public sealed class TripCreatedHandler
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly InboxRepository _inboxRepository;
        private readonly ILogger<TripCreatedHandler> _logger;

        public TripCreatedHandler(
            DriverLocator.DriverLocatorClient locator,
            IUnitOfWork unitOfWork,
            InboxRepository inboxRepository,
            ILogger<TripCreatedHandler> logger)
        {
            _unitOfWork = unitOfWork;
            _inboxRepository = inboxRepository;
            _logger = logger;
        }

        private const string Consumer = "dispatch-service.trip-created";

        public async Task HandleAsync(Guid messageId, TripCreated evt, CancellationToken ct)
        {
            await _unitOfWork.BeginAsync(ct);

            if (!await _inboxRepository.TryAddAsync(new InboxMessage(messageId, Consumer)))
            {
                // duplicate
                _logger.LogInformation("Duplicate {MessageId} for trip {TripId}, skipping", messageId, evt.RideId);
                return;
            }

           
        }
    }
}

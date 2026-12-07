using Dispatch.Worker.RideMatches.Repositories;
using Google.Protobuf.Compiler;
using RideHailing.BuildingBlocks.Data.Interfaces;
using RideHailing.BuildingBlocks.Inbox;
using RideHailing.Contracts.Trips;

namespace Dispatch.Worker.Trips.Handlers
{
    public sealed class TripCancelledHandler
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly InboxRepository _inboxRepository;
        private readonly RideMatchRepository _matchRepository;
        private readonly ILogger<TripCancelledHandler> _logger;

        public TripCancelledHandler(
            IUnitOfWork unitOfWork, 
            InboxRepository inboxRepository, 
            RideMatchRepository matchRepository, 
            ILogger<TripCancelledHandler> logger)
        {
            _inboxRepository = inboxRepository;
            _unitOfWork = unitOfWork;
            _matchRepository = matchRepository;
            _logger = logger;
        }

        private const string Consumer = "dispatch-service.trip-cancelled";
        public async Task HandleAsync(Guid messageId, TripCancelled evt, CancellationToken ct)
        {
            await _unitOfWork.BeginAsync(ct);

            if (!await _inboxRepository.TryAddAsync(new InboxMessage(messageId, Consumer)))
            {
                // duplicate
                _logger.LogInformation("Duplicate {MessageId} for ride {RideId}, skipping", messageId, evt.RideId);
                return;
            }

            if (!await _matchRepository.TryCancelAsync(evt.RideId, evt.Version))
            {
                _logger.LogInformation("Match for ride {RideId} not cancellable (already terminal or newer version), ignoring", evt.RideId);
                await _unitOfWork.CommitAsync(ct);
                return;
            }

            await _unitOfWork.CommitAsync(ct);
            _logger.LogInformation("Matching cancelled for ride {RideId}, trip version {Version}", evt.RideId, evt.Version);
        }
    }
}

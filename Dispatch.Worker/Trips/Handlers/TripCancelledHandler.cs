using Dispatch.Worker.Reservations;
using Dispatch.Worker.RideMatches.Enums;
using Dispatch.Worker.RideMatches.Model;
using Dispatch.Worker.RideMatches.Repositories;
using RideHailing.BuildingBlocks.Data.Interfaces;
using RideHailing.BuildingBlocks.Inbox;
using RideHailing.BuildingBlocks.Outbox;
using RideHailing.Contracts.Dispatch;
using RideHailing.Contracts.Setup;
using RideHailing.Contracts.Trips;
using System.Text.Json;

namespace Dispatch.Worker.Trips.Handlers
{
    public sealed class TripCancelledHandler
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly InboxRepository _inboxRepository;
        private readonly OutboxRepository _outboxRepository;
        private readonly RideMatchRepository _matchRepository;
        private readonly OfferAttemptRepository _offerAttemptsRepository;
        private readonly DriverReservations _reservations;
        private readonly ILogger<TripCancelledHandler> _logger;

        public TripCancelledHandler(
            IUnitOfWork unitOfWork,
            InboxRepository inboxRepository,
            RideMatchRepository matchRepository,
            ILogger<TripCancelledHandler> logger,
            OfferAttemptRepository offerAttemptsRepository,
            OutboxRepository outboxRepository,
            DriverReservations reservations)
        {
            _inboxRepository = inboxRepository;
            _unitOfWork = unitOfWork;
            _matchRepository = matchRepository;
            _logger = logger;
            _offerAttemptsRepository = offerAttemptsRepository;
            _outboxRepository = outboxRepository;
            _reservations = reservations;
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

            var cancelled = await _matchRepository.TryCancelAsync(evt.RideId, evt.Version);

            if (cancelled is null)
            {
                _logger.LogInformation("Match for ride {RideId} not cancellable (already terminal or newer version), ignoring", evt.RideId);
                await _unitOfWork.CommitAsync(ct);
                return;
            }

            if (cancelled.DriverId is not null)
            {
                await _offerAttemptsRepository.SetOutcomeAsync(cancelled.RideId, cancelled.DriverId, OfferOutcome.Cancelled);

                // withdraw offer after cancellation
                var withdrawn = new OfferWithdrawn(Guid.NewGuid(), cancelled.RideId, cancelled.DriverId, "Ride cancelled", DateTimeOffset.UtcNow);

                await _outboxRepository.AddAsync(new OutboxMessage
                {
                    MessageId = withdrawn.EventId,
                    Topic = Topics.DriverOffers,
                    MessageKey = cancelled.DriverId,
                    Type = nameof(OfferWithdrawn),
                    Payload = JsonSerializer.Serialize(withdrawn)
                });
            }


            await _unitOfWork.CommitAsync(ct);

            // release reservetion from redis
            if (cancelled.DriverId is not null)
            {
                await _reservations.ReleaseAsync(cancelled.DriverId, cancelled.RideId);
                await _reservations.ClearBusyAsync(cancelled.DriverId, cancelled.RideId);
            }

            _logger.LogInformation("Matching cancelled for ride {RideId}, trip version {Version}", evt.RideId, evt.Version);
        }
    }
}

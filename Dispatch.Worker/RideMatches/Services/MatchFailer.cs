using Dispatch.Worker.RideMatches.Repositories;
using RideHailing.BuildingBlocks.Data.Interfaces;
using RideHailing.BuildingBlocks.Outbox;
using RideHailing.Contracts.Dispatch;
using RideHailing.Contracts.Setup;
using System.Text.Json;

namespace Dispatch.Worker.RideMatches.Services
{
    public sealed class MatchFailer
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly RideMatchRepository _rideMatchRepository;
        private readonly OutboxRepository _outboxRepository;

        public MatchFailer(IUnitOfWork unitOfWork, RideMatchRepository rideMatchRepository, OutboxRepository outboxRepository)
        {
            _unitOfWork = unitOfWork;
            _rideMatchRepository = rideMatchRepository;
            _outboxRepository = outboxRepository;
        }

        public async Task FailAsync(Guid rideId, string reason, CancellationToken ct)
        {
            await _unitOfWork.BeginAsync(ct);

            // tryes to mark ride as expired if time is up and ride status is Searching or Offered
            if (!await _rideMatchRepository.TryFailExpiredAsync(rideId))
            {
                return;
            }

            var evt = new MatchFailed(Guid.NewGuid(), rideId, reason, DateTimeOffset.UtcNow);
            await _outboxRepository.AddAsync(new OutboxMessage
            {
                MessageId = evt.EventId,
                Topic = Topics.DispatchEvents,
                MessageKey = rideId.ToString(),
                Type = nameof(MatchFailed),
                Payload = JsonSerializer.Serialize(evt)
            });

            await _unitOfWork.CommitAsync(ct);
        }
    }
}

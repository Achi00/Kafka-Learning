using RideHailing.BuildingBlocks.Data.Interfaces;
using RideHailing.BuildingBlocks.Outbox;
using RideHailing.Contracts.Rides;
using RideHailing.Contracts.Setup;
using Rides.Api.Rides.Commands;
using Rides.Api.Rides.Repositories;
using System.Text.Json;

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
        public async Task<bool> HandleAsync(Guid rideId, CancellRide command, CancellationToken ct)
        {
            await _unitOfWork.BeginAsync(ct);

            if (!await _rideRepository.TryCancelAsync(rideId, command.RiderId))
            {
                return false;
            }

            var evt = new RideCancelled(Guid.NewGuid(), rideId, command.RiderId, DateTimeOffset.UtcNow);

            await _outboxRepository.AddAsync(new OutboxMessage
            {
                MessageId = evt.EventId,
                Topic = Topics.RideEvents,
                MessageKey = rideId.ToString(),
                Type = nameof(RideCancelled),
                Payload = JsonSerializer.Serialize(evt)
            });

            await _unitOfWork.CommitAsync(ct);

            return true;
        }
    }
}

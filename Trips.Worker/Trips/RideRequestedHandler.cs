using RideHailing.BuildingBlocks.Data.Interfaces;
using RideHailing.BuildingBlocks.Inbox;
using RideHailing.Contracts.Setup.Rides;

namespace Trips.Worker.Trips
{
    public sealed class RideRequestedHandler
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly InboxRepository _inboxRepository;
        private readonly TripRepository _tripRepository;

        public RideRequestedHandler(IUnitOfWork unitOfWork, InboxRepository inboxRepository, TripRepository tripRepository)
        {
            _unitOfWork = unitOfWork;
            _inboxRepository = inboxRepository;
            _tripRepository = tripRepository;
        }
        private const string Consumer = "trip-service.ride-requested";

        public async Task HandleAsync(Guid messageId, RideRequested evt, CancellationToken ct)
        {

        }
    }
}

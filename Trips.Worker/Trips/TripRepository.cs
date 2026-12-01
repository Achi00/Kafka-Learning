using Dapper;
using RideHailing.BuildingBlocks.Data.Interfaces;

namespace Trips.Worker.Trips
{
    public sealed class TripRepository
    {
        private readonly IUnitOfWork _unitOfWork;

        public TripRepository(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }

        public Task CreateTripAsync(Trip trip)
        {
            return _unitOfWork.Connection.ExecuteAsync("""
                INSERT INTO dbo.Trips (RideId, RiderId, PickupLat, PickupLng, Status, RequestedAt)
            VALUES (@RideId, @RiderId, @PickupLat, @PickupLng, @Status, @RequestedAt)
            """, trip, _unitOfWork.Transaction);
        }
    }
}

using Dapper;
using RideHailing.BuildingBlocks.Data.Interfaces;
using Rides.Api.Rides.Models;

namespace Rides.Api.Rides.Repositories
{
    public class RideRepository
    {
        private readonly IUnitOfWork _unitOfWork;

        public RideRepository(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }

        public Task CreateRide(Ride ride)
        {
            const string sql = """
                INSERT INTO dbo.Rides (Id, RiderId, PickupLat, PickupLng, Status, RequestedAt)
                VALUES (@Id, @RiderId, @PickupLat, @PickupLng, @Status, @RequestedAt)
             """;

            var data = new
            {
                ride.Id,
                ride.RiderId,
                ride.PickupLat,
                ride.PickupLng,
                Status = ride.Status.ToString(),
                ride.RequestedAt
            };

            return _unitOfWork.Connection.ExecuteAsync(
                sql, 
                data, 
                _unitOfWork.Transaction);
        }

        // set status on requested ride
        public async Task<string?> TryCancelAsync(Guid rideId, string riderId)
        {
            return await _unitOfWork.Connection.QuerySingleOrDefaultAsync<string>("""
                UPDATE dbo.Rides SET Status = 'Cancelled'
                OUTPUT inserted.RiderId
                HERE Id = @RideId AND RiderId = @RiderId AND Status = 'Requested'
            """, new { RideId = rideId, RiderId = riderId }, _unitOfWork.Transaction);
        }
    }
}

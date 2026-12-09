using Dapper;
using Dispatch.Worker.RideMatches.Model;
using RideHailing.BuildingBlocks.Data.Interfaces;

namespace Dispatch.Worker.RideMatches.Repositories
{
    public sealed class OfferAttemptRepository
    {
        private readonly IUnitOfWork _unitOfWork;

        public OfferAttemptRepository(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }

        public Task AddAsync(OfferAttempt offerAttempt)
        {
            return _unitOfWork.Connection.ExecuteAsync("""
                INSERT INTO dbo.OfferAttempts (RideId, DriverId, OfferedAt, ExpiresAt, Outcome, RespondedAt)
                VALUES (@RideId, @DriverId, @OfferedAt, @ExpiresAt, @Outcome, @RespondedAt)
                """, 
                new {offerAttempt.RideId, offerAttempt.DriverId, offerAttempt.OfferedAt, offerAttempt.ExpiresAt, offerAttempt.Outcome, offerAttempt.RespondedAt},
                _unitOfWork.Transaction);
        }

        public Task<IEnumerable<Guid>> GetTriedDriverIdsAsync(Guid rideId)
        {
            return _unitOfWork.Connection.QueryAsync<Guid>("""
                SELECT * from dbo.OfferAttempts
                WHERE RideId = @RideId
                """, new { rideId}, _unitOfWork.Transaction);
        }
    }
}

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

        // will need lookups frequently, will use hashet
        public async Task<HashSet<string>> GetTriedDriverIdsAsync(Guid rideId)
        {
            var ids = await _unitOfWork.Connection.QueryAsync<string>("""
                SELECT * from dbo.OfferAttempts
                WHERE RideId = @RideId
                """, new { rideId}, _unitOfWork.Transaction);

            return ids.ToHashSet();
        }
    }
}

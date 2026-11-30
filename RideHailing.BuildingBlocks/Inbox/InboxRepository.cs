using Dapper;
using Microsoft.Data.SqlClient;
using RideHailing.BuildingBlocks.Data.Interfaces;

namespace RideHailing.BuildingBlocks.Inbox
{
    public sealed class InboxRepository
    {
        private readonly IUnitOfWork _unitOfWork;

        public InboxRepository(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }

        /// <summary>
        /// Records that this consumer handled the message, inside the current transaction.
        /// Returns false if it was already handled (duplicate).
        /// </summary>

        public async Task<bool> TryAddAsync(Guid messageId, string consumer)
        {
            try
            {
                await _unitOfWork.Connection.ExecuteAsync(
                    "INSERT INTO dbo.InboxMessages (MessageId, Consumer) VALUES (@MessageId, @Consumer)",
                    new { MessageId = messageId, Consumer = consumer },
                    _unitOfWork.Transaction
                );

                return true;
            }
            catch (SqlException ex) when (ex.Number is 2627 or 2601)
            {
                return false;
            }
        }
    }
}

using Dapper;
using Dispatch.Worker.Reservations;
using Dispatch.Worker.RideMatches.Enums;
using RideHailing.BuildingBlocks.Data.Interfaces;

namespace Dispatch.Worker.Workers
{
    public sealed class ReconcilerWorker : BackgroundService
    {
        private readonly IDbConnectionFactory _connectionFactory;
        private readonly DriverReservations _driverReservations;
        private readonly ILogger<ReconcilerWorker> _logger;

        public ReconcilerWorker(IDbConnectionFactory connectionFactory, DriverReservations driverReservations, ILogger<ReconcilerWorker> logger)
        {
            _connectionFactory = connectionFactory;
            _driverReservations = driverReservations;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            // for startup only
            await ReconcileAsync(stoppingToken);
            // every 30 sec
            using var timer = new PeriodicTimer(TimeSpan.FromSeconds(30));
            while (await timer.WaitForNextTickAsync(stoppingToken))
            {
                await ReconcileAsync(stoppingToken);
            }
        }

        // checks if slq and redis data are matching, to avoid out of sync state on driver status
        private async Task ReconcileAsync(CancellationToken ct)
        {
            const int PageSize = 1000;
            var lastRideId = Guid.Empty;
            while (true)
            {
                try
                {
                    // get data from slq, only 1000 at the time, list is fine
                    List<(string DriverId, Guid RideId)> page;
                    await using (var conn = _connectionFactory.CreateConnection())
                    {
                        page = (await conn.QueryAsync<(string DriverId, Guid RideId)>($"""
                        SELECT TOP (@PageSize) CurrentDriverId AS DriverId, RideId
                        FROM dbo.RideMatches
                        WHERE Status = '{nameof(RideMatchStatus.Matched)}' AND RideId > @LastRideId
                        ORDER BY RideId
                        """, new { PageSize, LastRideId = lastRideId })).ToList();
                    }

                    // add in redis if missing, idempotent, checks in local dictionart which takes data from sql
                    foreach (var (driverId, rideId) in page)
                    {
                        await _driverReservations.MarkBusyAsync(driverId, rideId);
                    }

                    if (page.Count < PageSize)
                    {
                        break;
                    }
                    // update to carry on after last frow
                    lastRideId = page[^1].RideId;
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    _logger.LogError(ex, "Busy-flag reconciliation failed, will retry next tick");
                }
            }
        }

        // check sql for source of truth to see driver id with matched status exists
        private async Task<bool> IsMatchedNowAsync(string driverId)
        {
            await using var conn = _connectionFactory.CreateConnection();
            return await conn.ExecuteScalarAsync<bool>($"""
                SELECT CASE WHEN EXISTS (
                    SELECT 1 FROM dbo.RideMatches
                    WHERE CurrentDriverId = @DriverId AND Status = '{nameof(RideMatchStatus.Matched)}'
                ) THEN 1 ELSE 0 END
                """, new { DriverId = driverId });
        }
    }
}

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
            try
            {
                Dictionary<string, Guid> matched;
                // get data from sql
                await using (var conn = _connectionFactory.CreateConnection())
                {
                    matched = (await conn.QueryAsync<(string DriverId, Guid RideId)>($"""
                        SELECT TOP (1000) CurrentDriverId AS DriverId, RideId FROM dbo.RideMatches
                        WHERE Status = '{nameof(RideMatchStatus.Matched)}'
                        """)).ToDictionary(r => r.DriverId, r => r.RideId);
                }

                // add in redis if missing, idempotent, checks in local dictionart which takes data from sql
                foreach (var (driverId, rideId) in matched)
                {
                    await _driverReservations.MarkBusyAsync(driverId, rideId);
                }

                // is busy in redis bit not mathes sql
                foreach (var driverId in await _driverReservations.GetBusyDriverIdsAsync())
                {
                    // if redis busy driverId and local dicntionary matches all data in inline carry on
                    if (matched.ContainsKey(driverId))
                    {
                        continue;
                    }
                    // re-check due to read write timing on above sql query, if driverId accepts ride, if sql also sayes not matched, driver is stale
                    if (await IsMatchedNowAsync(driverId))
                    {
                        continue;
                    }
                    await _driverReservations.ForceClearBusyAsync(driverId);
                    _logger.LogWarning("Removed stale busy flag for {DriverId}", driverId);
                }
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _logger.LogError(ex, "Busy-flag reconciliation failed, will retry next tick");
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

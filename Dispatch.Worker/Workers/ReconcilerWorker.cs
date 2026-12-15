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
            const int BatchSize = 500;
            var batch = new List<string>(BatchSize);
            try
            {
                while (true)
                {
                    await RemoveStaleAsync(batch);
                }
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _logger.LogError(ex, "Busy-flag reconciliation failed, will retry next tick");
            }
        }

        // redis check against sql
        private async Task RemoveStaleAsync(List<string> driverIds)
        {
            // at most this hashs set will be same size as BatchSize ~ 500
            HashSet<string> stillMatched;
            await using (var conn = _connectionFactory.CreateConnection())
            {
                stillMatched = (await conn.QueryAsync<string>($"""
                    SELECT CurrentDriverId FROM dbo.RideMatches
                    WHERE Status = '{nameof(RideMatchStatus.Matched)}' AND CurrentDriverId IN @Ids
                    """, new { Ids = driverIds })).ToHashSet();
            }

            // remove stale drivers from redis based on sql reads
            foreach (var driverId in driverIds.Where(id => !stillMatched.Contains(id)))
            {
                await _driverReservations.ForceClearBusyAsync(driverId);
                _logger.LogWarning("Removed stale busy flag for {DriverId}", driverId);
            }
        }
    }
}

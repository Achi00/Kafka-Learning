using Confluent.Kafka;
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
            using var timer = new PeriodicTimer(TimeSpan.FromSeconds(30));
            while (await timer.WaitForNextTickAsync(stoppingToken))
            {
                await ReconcileAsync(stoppingToken);
            }
        }

        private async Task ReconcileAsync(CancellationToken ct)
        {
            Dictionary<string, Guid> matched;
            await using (var conn = _connectionFactory.CreateConnection())
            {
                matched = (await conn.QueryAsync<(string DriverId, Guid RideId)>($"""
                SELECT CurrentDriverId AS DriverId, RideId FROM dbo.RideMatches
                WHERE Status = '{nameof(RideMatchStatus.Matched)}'
                """)).ToDictionary(r => r.DriverId, r => r.RideId);
            }
           
        }
    }
}

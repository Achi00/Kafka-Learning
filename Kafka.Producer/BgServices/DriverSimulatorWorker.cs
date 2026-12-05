using Confluent.Kafka;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using RideHailing.Contracts.Setup;
using System.Text.Json;

namespace DriverSimulator.BgServices
{
    public sealed class DriverSimulatorWorker : BackgroundService
    {
        private readonly IProducer<string, string> _producer;
        private readonly ILogger<DriverSimulatorWorker> _logger;
        // tracking driver initial locations and updating by N meters, not randomized
        private readonly Dictionary<string, (double Lat, double Lng)> _positions = new();

        private readonly Random _random = new();

        public DriverSimulatorWorker(IProducer<string, string> producer, ILogger<DriverSimulatorWorker> logger)
        {
            _producer = producer;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken ct)
        {
            // randomize same way ase before in producer
            int i = 1;
            while (!ct.IsCancellationRequested)
            {
                // randomize data, 50 drivers
                var driverId = $"driver-{_random.Next(1, 51)}";

                /* 
                 * creates random location and stored in dict above, 
                 * then updated by N meters every second for consistant locatuion updates, 
                 * not randomized spawns every time
                 */
                (double lat, double lng) = NextPosition(driverId);

                var location = new DriverLocation(
                    Guid.NewGuid(), driverId,
                    lat, 
                    lng,
                    DateTimeOffset.UtcNow
                );

                await SendAsync(location, ct);

                // every 10th is duplicate
                if (i % 10 == 0)
                {
                    await SendAsync(location, ct);   // duplicate: same event twice
                }

                // every 15th is stele, -10 seconds behind
                if (i % 15 == 0)
                {
                    await SendAsync(location with
                    {
                        EventId = Guid.NewGuid(),
                        Timestamp = DateTimeOffset.UtcNow.AddSeconds(-10)
                    }, ct);
                }

                i++;
                await Task.Delay(500, ct);

            }
        }

        private async Task SendAsync(DriverLocation location, CancellationToken ct)
        {
            var message = new Message<string, string>
            {
                Key = location.DriverId,
                Value = JsonSerializer.Serialize(location)
            };

            var result = await _producer.ProduceAsync(Topics.DriverLocations, message, ct);
            _logger.LogInformation("{DriverId} -> p{Partition} o{Offset}",
                location.DriverId, result.Partition.Value, result.Offset.Value);
        }

        private (double Lat, double Lng) NextPosition(string driverId)
        {
            if (!_positions.TryGetValue(driverId, out var p))
            {
                // start somewhere in Tbilisi
                p = (41.65 + _random.NextDouble() * 0.15, 44.70 + _random.NextDouble() * 0.25);   
            }

            // about 0–30 m per tick in a random direction (0.0001degree ~ 11 m)
            p = (p.Lat + (_random.NextDouble() - 0.5) * 0.0005,
                 p.Lng + (_random.NextDouble() - 0.5) * 0.0005);

            // update dict tracking
            _positions[driverId] = p;

            return p;
        }
    }
}

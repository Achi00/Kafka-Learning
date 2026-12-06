using Confluent.Kafka;
using Microsoft.Extensions.Options;
using RideHailing.BuildingBlocks.Kafka;
using RideHailing.Contracts.Setup;

namespace Dispatch.Worker.Messaging
{
    public sealed class TripEventsConsumer(IOptions<KafkaOptions> kafkaOptions,
        IOptions<KafkaConsumerOptions> consumerOptions,
        IServiceScopeFactory scopeFactory,
        DeadLetterPublisher deadLetters,
        ILogger<TripEventsConsumer> logger) : BackgroundService
    {
        protected override Task ExecuteAsync(CancellationToken stoppingToken)
        {
            // dedicated thread
            return Task.Factory.StartNew(() => ConsumeLoop(stoppingToken), stoppingToken, TaskCreationOptions.LongRunning, TaskScheduler.Default);
        }
        private void ConsumeLoop(CancellationToken ct)
        {
            var config = new ProducerConfig
            {
                BootstrapServers = KafkaDefaults.BootstrapServers,
                Acks = Acks.All,
                EnableIdempotence = true
            };

            using var producer = new ProducerBuilder<string, string>(config).Build();
        }
    }
}

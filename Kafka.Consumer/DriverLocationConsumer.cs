using Confluent.Kafka;
using Microsoft.Extensions.Options;
using RideHailing.BuildingBlocks.Kafka;
using RideHailing.Contracts.Setup;

namespace LocationService
{
    public sealed class DriverLocationConsumer(
        IOptions<KafkaOptions> kafkaOptions,
        IOptions<KafkaConsumerOptions> consumerOptions,
        IServiceScopeFactory scopeFactory,
        IOptions<KafkaConsumerOptions> driverOptions,
        DeadLetterPublisher deadLetters,
        ILogger<DriverLocationConsumer> logger) : KafkaConsumerService(kafkaOptions, consumerOptions, deadLetters, logger)
    {
        protected override string SourceTopic => Topics.DriverLocations;

        protected override Task ProcessAsync(ConsumeResult<string, string> cr, CancellationToken ct)
        {
            throw new NotImplementedException();
        }
    }
}
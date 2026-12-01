using Microsoft.Extensions.Options;
using RideHailing.BuildingBlocks.Kafka;
using RideHailing.Contracts.Setup;

namespace Trips.Worker.Messaging
{
    public sealed class RideEventsConsumer(
    IOptions<KafkaOptions> kafkaOptions,
    IOptions<KafkaConsumerOptions> consumerOptions,
    IServiceScopeFactory scopeFactory,
    DeadLetterPublisher deadLetters,
    ILogger<RideEventsConsumer> logger)
    {
    }
}

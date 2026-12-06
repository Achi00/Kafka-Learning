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
        ILogger<TripEventsConsumer> logger) : KafkaConsumerService(kafkaOptions, consumerOptions, deadLetters, logger)
    {
        protected override string SourceTopic => Topics.TripEvents;

        protected override Task ProcessAsync(ConsumeResult<string, string> cr, CancellationToken ct)
        {
            throw new NotImplementedException();
        }
    }
}

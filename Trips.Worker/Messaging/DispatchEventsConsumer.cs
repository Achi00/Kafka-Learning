using Confluent.Kafka;
using Microsoft.Extensions.Options;
using RideHailing.BuildingBlocks.Kafka;
using RideHailing.BuildingBlocks.Validations;
using RideHailing.Contracts.Setup;
using RideHailing.Contracts.Trips;
using System.ComponentModel.DataAnnotations;

namespace Trips.Worker.Messaging
{
    public sealed class DispatchEventsConsumer(
        IOptions<KafkaOptions> kafkaOptions,
        IOptions<KafkaConsumerOptions> consumerOptions,
        DeadLetterPublisher deadLetters,
        ILogger<DispatchEventsConsumer> logger) : KafkaConsumerService(kafkaOptions, consumerOptions, deadLetters, logger)
    {
        protected override string SourceTopic => Topics.DispatchEvents;

        protected override async Task ProcessAsync(ConsumeResult<string, string> cr, CancellationToken ct)
        {
            if (!TryReadMessageHeaders(cr, out _, out var messageType))
            {
                await DeadLetters.PublishAsync(cr, SourceTopic,
                    new ValidationException("Missing or invalid message-id / message-type header"), ct);
                return;
            }

            switch (messageType)
            {
                case nameof(TripDriverAssigned):
                    var requested = await DeserializeOrDeadLetterAsync<TripDriverAssigned>(cr, e => e.Validate(), ct);
                    if (requested is null) return;

                    break;

            }
        }
    }
}

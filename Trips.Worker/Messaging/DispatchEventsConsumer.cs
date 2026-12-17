using Confluent.Kafka;
using Microsoft.Extensions.Options;
using RideHailing.BuildingBlocks.Kafka;
using RideHailing.BuildingBlocks.Validations;
using RideHailing.Contracts.Setup;
using RideHailing.Contracts.Trips;
using System.ComponentModel.DataAnnotations;
using Trips.Worker.Trips.Handlers.Interfaces;

namespace Trips.Worker.Messaging
{
    public sealed class DispatchEventsConsumer(
        IOptions<KafkaOptions> kafkaOptions,
        IOptions<KafkaConsumerOptions> consumerOptions,
        IServiceScopeFactory scopeFactory,
        DeadLetterPublisher deadLetters,
        ILogger<DispatchEventsConsumer> logger) : KafkaConsumerService(kafkaOptions, consumerOptions, deadLetters, logger)
    {
        protected override string SourceTopic => Topics.DispatchEvents;

        protected override async Task ProcessAsync(ConsumeResult<string, string> cr, CancellationToken ct)
        {
            // no identity or type permanent failure
            if (!TryReadMessageHeaders(cr, out var messageId, out var messageType))
            {
                await DeadLetters.PublishAsync(cr, SourceTopic,
                    new ValidationException("Missing or invalid message-id / message-type header"), ct);
                return;
            }

            switch (messageType)
            {
                case nameof(TripDriverAssigned):
                    var assigned = await DeserializeOrDeadLetterAsync<TripDriverAssigned>(cr, e => e.Validate(), ct);
                    if (assigned is null) return;

                    await using (var scope = scopeFactory.CreateAsyncScope())
                        await scope.ServiceProvider.GetRequiredService<IEventHandler<TripDriverAssigned>>().HandleAsync(messageId, assigned, ct);
                    break;

                case nameof(TripMatchFailed):
                    var failed = await DeserializeOrDeadLetterAsync<TripMatchFailed>(cr, e => e.Validate(), ct);
                    if (failed is null) return;

                    await using (var scope = scopeFactory.CreateAsyncScope())
                        await scope.ServiceProvider.GetRequiredService<IEventHandler<TripMatchFailed>>().HandleAsync(messageId, failed, ct);
                    break;
            }
        }
    }
}

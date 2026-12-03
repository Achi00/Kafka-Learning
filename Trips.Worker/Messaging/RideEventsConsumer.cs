using Confluent.Kafka;
using Microsoft.Extensions.Options;
using RideHailing.BuildingBlocks.Kafka;
using RideHailing.Contracts.Rides;
using RideHailing.Contracts.Setup;
using System.ComponentModel.DataAnnotations;
using System.Text;
using System.Text.Json;
using Trips.Worker.Trips.Handlers;

namespace Trips.Worker.Messaging
{
    public sealed class RideEventsConsumer(
    IOptions<KafkaOptions> kafkaOptions,
    IOptions<KafkaConsumerOptions> consumerOptions,
    IServiceScopeFactory scopeFactory,
    DeadLetterPublisher deadLetters,
    ILogger<RideEventsConsumer> logger) : BackgroundService
    {
        protected override Task ExecuteAsync(CancellationToken stoppingToken)
        {
            // dedicated thread, same philosopy as DriverLocationConsumer
            return Task.Factory.StartNew(() => ConsumeLoop(stoppingToken), stoppingToken, TaskCreationOptions.LongRunning, TaskScheduler.Default);
        }

        private void ConsumeLoop(CancellationToken ct)
        {
            var config = new ConsumerConfig
            {
                BootstrapServers = kafkaOptions.Value.BootstrapServers,
                GroupId = consumerOptions.Value.GroupId,
                AutoOffsetReset = AutoOffsetReset.Earliest,
                EnableAutoCommit = true,
                EnableAutoOffsetStore = false,
                PartitionAssignmentStrategy = PartitionAssignmentStrategy.CooperativeSticky
            };

            // create consumer and subscribe on RideEvents topic
            using var consumer = new ConsumerBuilder<string, string>(config)
                .SetErrorHandler((_, e) => logger.LogError("Kafka error: {Reason} (fatal: {IsFatal})", e.Reason, e.IsFatal))
                .SetPartitionsAssignedHandler((_, parts) =>
                    logger.LogInformation("Assigned: [{Partitions}]", string.Join(", ", parts.Select(p => $"{p.Topic}[{p.Partition.Value}]"))))
                .SetPartitionsRevokedHandler((_, parts) =>
                    logger.LogInformation("Revoked: [{Partitions}]", string.Join(", ", parts.Select(p => $"{p.Topic}[{p.Partition.Value}]"))))
                .Build();

            consumer.Subscribe(Topics.RideEvents);

            try
            {
                while (!ct.IsCancellationRequested)
                {
                    ConsumeResult<string, string> cr;
                    try
                    {
                        cr = consumer.Consume(ct);
                    }
                    catch (ConsumeException ex) when (!ex.Error.IsFatal)
                    {
                        logger.LogWarning(ex, "Consume error, continuing");
                        continue;
                    }

                    // sync async bridge, not uase await because we dont want to return this thread back to caller
                    ProcessAsync(cr, ct).GetAwaiter().GetResult();
                    StoreOffset(consumer, cr);
                }
            }
            catch (OperationCanceledException)
            {
                // normal shutdown
            }
            finally
            {
                consumer.Close();
            }
        }
        private async Task ProcessAsync(ConsumeResult<string, string> cr, CancellationToken ct)
        {
            // no identity or type  permanent failure
            if (!TryReadHeader(cr, "message-id", out var rawId) || !Guid.TryParse(rawId, out var messageId) ||
                !TryReadHeader(cr, "message-type", out var messageType))
            {
                await deadLetters.PublishAsync(cr, Topics.RideEvents,
                    new ValidationException("Missing or invalid message-id / message-type header"), ct);
                return;
            }

            // TODO: if we add RideCancelled event later or more, maybe new solutions is needed
            switch (messageType)
            {
                // ride request event
                case nameof(RideRequested):
                    await HandleRideRequestedAsync(cr, messageId, ct);
                    break;
                case nameof(RideCancelled):
                    await HandleRideCancelledAsync(cr, messageId, ct);
                    break;

                default:
                    // valid event we dont care about yet!! unknown event or type
                    logger.LogDebug("Ignoring {MessageType} at p{Partition} o{Offset}",
                        messageType, cr.Partition.Value, cr.Offset.Value);
                    break;
            }
        }

        // deserialize event, in case of invalid json format pass to dlq else pass to hanlder
        private async Task HandleRideRequestedAsync(ConsumeResult<string, string> cr, Guid messageId, CancellationToken ct)
        {
            RideRequested evt;
            try
            {
                evt = JsonSerializer.Deserialize<RideRequested>(cr.Message.Value, JsonOptions)
                      ?? throw new JsonException("Payload deserialized to null");
                Validate(evt);
            }
            catch (Exception ex) when (ex is JsonException or ValidationException)
            {
                await deadLetters.PublishAsync(cr, Topics.RideEvents, ex, ct);
                return;
            }

            await using var scope = scopeFactory.CreateAsyncScope();
            var handler = scope.ServiceProvider.GetRequiredService<RideRequestedHandler>();
            await handler.HandleAsync(messageId, evt, ct);
        }
        private async Task HandleRideCancelledAsync(ConsumeResult<string, string> cr, Guid messageId, CancellationToken ct)
        {
            RideCancelled? evt;
            try
            {
                 evt = JsonSerializer.Deserialize<RideCancelled>(cr.Message.Value, JsonOptions);

                if (evt is null)
                {
                    // already send to dlq
                    return;
                }
            }
            catch (Exception ex) when (ex is JsonException or ValidationException)
            {
                // publish to dlq
                await deadLetters.PublishAsync(cr, Topics.RideEvents, ex, ct);
                return;
            }

            await using var scope = scopeFactory.CreateAsyncScope();
            var handler = scope.ServiceProvider.GetRequiredService<RideCancelledHandler>();
            await handler.HandleAsync(messageId, evt, ct);
        }

        // validation, only tide to one event, needs fixing
        private static void Validate(RideRequested e)
        {
            if (e.EventId == Guid.Empty) throw new ValidationException("EventId is empty");
            if (e.RideId == Guid.Empty) throw new ValidationException("RideId is empty");
            if (string.IsNullOrWhiteSpace(e.RiderId)) throw new ValidationException("RiderId is empty");
            if (e.PickupLat is < -90 or > 90) throw new ValidationException($"PickupLat out of range: {e.PickupLat}");
            if (e.PickupLng is < -180 or > 180) throw new ValidationException($"PickupLng out of range: {e.PickupLng}");
        }

        private static bool TryReadHeader(ConsumeResult<string, string> cr, string key, out string value)
        {
            if (cr.Message.Headers is not null && cr.Message.Headers.TryGetLastBytes(key, out var bytes))
            {
                value = Encoding.UTF8.GetString(bytes);
                return true;
            }

            value = "";
            return false;
        }

        private void StoreOffset(IConsumer<string, string> consumer, ConsumeResult<string, string> cr)
        {
            try
            {
                consumer.StoreOffset(cr);
            }
            catch (KafkaException ex) when (ex.Error.Code == ErrorCode.Local_State)
            {
                logger.LogWarning("Partition {Partition} revoked before storing offset {Offset}",
                    cr.Partition.Value, cr.Offset.Value);
            }
        }

        private static readonly JsonSerializerOptions JsonOptions = new()
        {
            RespectRequiredConstructorParameters = true,
            RespectNullableAnnotations = true
        };
    }
}

using LocationService;
using LocationService.Handlers;
using LocationService.Storege;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using RideHailing.BuildingBlocks.Kafka;
using RideHailing.Contracts.Setup;
using StackExchange.Redis;

var builder = Host.CreateApplicationBuilder(args);

builder.Services.AddKafka();
builder.Services.AddOptions<KafkaConsumerOptions>()
    .BindConfiguration(KafkaConsumerOptions.Section)
    .ValidateDataAnnotations()
    .ValidateOnStart();

builder.Services.AddSingleton<IDriverLocationStore, RedisDriverLocationStore>();
builder.Services.AddScoped<IDriverLocationHandler, DriverLocationHandler>();
builder.Services.AddSingleton<DeadLetterPublisher>();
builder.Services.AddHostedService<DriverLocationConsumer>();

builder.Services.AddSingleton<IConnectionMultiplexer>(
    ConnectionMultiplexer.Connect(
        builder.Configuration["Redis:ConnectionString"]!
    )
);

var host = builder.Build();

var kafka = host.Services.GetRequiredService<IOptions<KafkaOptions>>().Value;
var consumerOptions = host.Services.GetRequiredService<IOptions<KafkaConsumerOptions>>().Value;

await KafkaConfig.EnsureTopicAsync(kafka.BootstrapServers, Topics.DriverLocations, Topics.DriverLocationsPartitions);
// dynamic changinf dlq and retry
await KafkaConfig.EnsureTopicAsync(kafka.BootstrapServers, Topics.DeadLetter(groupId: consumerOptions.GroupId, topic: Topics.DriverLocations), 1);
await KafkaConfig.EnsureTopicAsync(kafka.BootstrapServers, Topics.Retry(groupId: consumerOptions.GroupId, topic: Topics.DriverLocations), Topics.DriverLocationsPartitions);

await host.RunAsync();
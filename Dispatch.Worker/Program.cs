using Dispatch.Worker.Messaging;
using Dispatch.Worker.Trips.Handlers;
using RideHailing.BuildingBlocks.Kafka;
using RideHailing.Contracts.Locations;
using RideHailing.Contracts.Setup;

var builder = Host.CreateApplicationBuilder(args);

// registed grpc clinet
builder.Services.AddGrpcClient<DriverLocator.DriverLocatorClient>(o =>
{
    o.Address = new Uri(builder.Configuration["Services:LocationService"]!);
});

builder.Services.AddKafka();
builder.Services.AddOptions<KafkaConsumerOptions>()
    .BindConfiguration(KafkaConsumerOptions.Section)
    .ValidateDataAnnotations()
    .ValidateOnStart();

builder.Services.AddSingleton<DeadLetterPublisher>();
builder.Services.AddScoped<TripCreatedHandler>();

builder.Services.AddHostedService<TripEventsConsumer>();

var host = builder.Build();
host.Run();

using Dispatch.Worker.Messaging;
using Dispatch.Worker.RideMatches.Repositories;
using Dispatch.Worker.Trips.Handlers;
using RideHailing.BuildingBlocks.Data;
using RideHailing.BuildingBlocks.Data.Interfaces;
using RideHailing.BuildingBlocks.Inbox;
using RideHailing.BuildingBlocks.Kafka;
using RideHailing.Contracts.Locations;
using RideHailing.Contracts.Setup;
using StackExchange.Redis;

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

builder.Services.AddSingleton<IDbConnectionFactory>(new SqlConnectionFactory(builder.Configuration["Database:DefaultConnection"]!));

builder.Services.AddSingleton<IConnectionMultiplexer>(
    ConnectionMultiplexer.Connect(
        builder.Configuration["Redis:ConnectionString"]!
    )
);

builder.Services.AddSingleton<DeadLetterPublisher>();

builder.Services.AddScoped<TripCreatedHandler>();
builder.Services.AddScoped<TripCancelledHandler>();
builder.Services.AddScoped<IUnitOfWork, UnitOfWork>();
builder.Services.AddScoped<InboxRepository>();
builder.Services.AddScoped<RideMatchRepository>();

builder.Services.AddHostedService<TripEventsConsumer>();

var host = builder.Build();
host.Run();

using Dispatch.Worker.Messaging;
using Dispatch.Worker.RideMatches.Repositories;
using Dispatch.Worker.Services;
using Dispatch.Worker.Trips.Handlers;
using Dispatch.Worker.Workers;
using RideHailing.BuildingBlocks.Data;
using RideHailing.BuildingBlocks.Data.Interfaces;
using RideHailing.BuildingBlocks.Inbox;
using RideHailing.BuildingBlocks.Kafka;
using RideHailing.BuildingBlocks.Outbox;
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

// dlq
builder.Services.AddSingleton<DeadLetterPublisher>();
builder.Services.AddHostedService<OutboxRelay>();

builder.Services.AddScoped<TripCreatedHandler>();
builder.Services.AddScoped<TripCancelledHandler>();
builder.Services.AddScoped<IUnitOfWork, UnitOfWork>();

builder.Services.AddScoped<InboxRepository>();
builder.Services.AddScoped<OutboxRepository>();

builder.Services.AddScoped<RideMatchRepository>();
// light class acts as repository, is to publish outbox of expired ride match and to update RideMatch in db
builder.Services.AddScoped<MatchFailer>();
// trip events worker TripCreated, TripCancelled
builder.Services.AddHostedService<TripEventsConsumer>();
// trip match validation worker, if match is timed out marks it as one
builder.Services.AddHostedService<MatchTimeoutWorker>();

var host = builder.Build();
host.Run();

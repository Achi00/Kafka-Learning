using RideHailing.BuildingBlocks.Data;
using RideHailing.BuildingBlocks.Data.Interfaces;
using RideHailing.BuildingBlocks.Inbox;
using RideHailing.BuildingBlocks.Kafka;
using RideHailing.BuildingBlocks.Outbox;
using RideHailing.BuildingBlocks.Outbox.Options;
using RideHailing.Contracts.Setup;
using Trips.Worker;
using Trips.Worker.Messaging;
using Trips.Worker.Trips;
using Trips.Worker.Trips.Handlers;

var builder = Host.CreateApplicationBuilder(args);
builder.Services.AddHostedService<Worker>();

var connectionString = builder.Configuration.GetConnectionString("TripServiceDb")
    ?? throw new InvalidOperationException("Connection string 'TripServiceDb' is missing.");

Console.WriteLine(connectionString);


builder.Services.AddKafka();
builder.Services.AddOptions<KafkaConsumerOptions>()
    .BindConfiguration("Kafka:Consumer")
    .ValidateDataAnnotations()
    .ValidateOnStart();

builder.Services.Configure<OutboxRelayOptions>(o =>
    o.Topics.Add(new TopicDefinition(Topics.RideEvents, Topics.RideEventsPartitions)));

builder.Services.AddSingleton<IDbConnectionFactory>(new SqlConnectionFactory(connectionString));
builder.Services.AddScoped<IUnitOfWork, UnitOfWork>();

builder.Services.AddScoped<InboxRepository>();
builder.Services.AddScoped<OutboxRepository>();
builder.Services.AddScoped<TripRepository>();
// business reaction to the event
builder.Services.AddScoped<RideRequestedHandler>();
builder.Services.AddScoped<RideCancelledHandler>();

// dlq and ride event worker
builder.Services.AddSingleton<DeadLetterPublisher>();
builder.Services.AddHostedService<RideEventsConsumer>();
builder.Services.AddHostedService<OutboxRelay>();

var host = builder.Build();
host.Run();

using Dispatch.Worker;
using RideHailing.Contracts.Locations;

var builder = Host.CreateApplicationBuilder(args);
builder.Services.AddHostedService<Worker>();

// registed grpc clinet
builder.Services.AddGrpcClient<DriverLocator.DriverLocatorClient>(o =>
{
    o.Address = new Uri(builder.Configuration["Services:LocationService"]!);
});

var host = builder.Build();
host.Run();

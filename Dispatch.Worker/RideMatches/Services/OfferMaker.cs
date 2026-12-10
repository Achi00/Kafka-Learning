using Dispatch.Worker.RideMatches.Enums;
using Dispatch.Worker.RideMatches.Model;
using Dispatch.Worker.RideMatches.Repositories;
using RideHailing.BuildingBlocks.Data.Interfaces;
using RideHailing.BuildingBlocks.Outbox;
using RideHailing.Contracts.Dispatch;
using RideHailing.Contracts.Locations;
using RideHailing.Contracts.Setup;
using StackExchange.Redis;
using System.Text.Json;

namespace Dispatch.Worker.RideMatches.Services
{
    public sealed class OfferMaker
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly RideMatchRepository _rideMatchRepository;
        private readonly OfferAttemptRepository _offerAttemptRepository;
        private readonly DriverLocator.DriverLocatorClient _driverLocatorClient;
        private readonly IConnectionMultiplexer _redis;
        private readonly IDatabase _db;
        private readonly OutboxRepository _outboxRepository;
        private readonly MatchFailer _matchFailer;
        private readonly ILogger<OfferMaker> _logger;

        // hard set timeout of offer do driver
        private readonly TimeSpan OfferTimeout = TimeSpan.FromSeconds(15);

        public OfferMaker(
            IUnitOfWork unitOfWork,
            RideMatchRepository rideMatchRepository,
            DriverLocator.DriverLocatorClient driverLocatorClient,
            IConnectionMultiplexer redis,
            OutboxRepository outboxRepository,
            MatchFailer matchFailer,
            OfferAttemptRepository offerAttemptRepository,
            ILogger<OfferMaker> logger)
        {
            _unitOfWork = unitOfWork;
            _rideMatchRepository = rideMatchRepository;
            _driverLocatorClient = driverLocatorClient;
            _redis = redis;
            _outboxRepository = outboxRepository;
            _matchFailer = matchFailer;
            _offerAttemptRepository = offerAttemptRepository;
            _db = _redis.GetDatabase();
            _logger = logger;
        }

        public async Task MakeNextOfferAsync(Guid rideId,CancellationToken ct)
        {
            // check if ride match exists
            var rideMatch = await _rideMatchRepository.GetAsync(rideId);

            // check ride status
            if (rideMatch is null)
            {
                _logger.LogInformation("Ride {RideId} was not found", rideId);
                return;
            }

            if (rideMatch.Status != RideMatchStatus.Searching)
            {
                _logger.LogInformation(
                    "Ride {RideId} has invalid status {Status}. Expected status: {ExpectedStatus}",
                    rideMatch.RideId,
                    rideMatch.Status,
                    RideMatchStatus.Searching);
                return;
            }

            // check deadline
            if (rideMatch.Deadline <= DateTime.UtcNow)
            {
                // mask as failed
                await _matchFailer.FailAsync(rideId, "Deadline passed", ct);
                return;
            }

            var request = new NearbyDriversRequest
            {
                Lat = rideMatch.PickupLat,
                Lng = rideMatch.PickupLng,
                RadiusKm = 3,
                Limit = 10
            };

            var triedDriverIds = await _offerAttemptRepository.GetTriedDriverIdsAsync(rideId);
            // call FindNearbyDrivers
            var response = await _driverLocatorClient.FindNearbyDriversAsync(request, deadline: DateTime.UtcNow.AddSeconds(2), cancellationToken: ct);

            // already sorted nearest-first; drop drivers this ride was offered to before
            var candidates = response.Drivers.Where(d => !triedDriverIds.Contains(d.DriverId));

            string? reservedDriverId = null;

            foreach (var candidate in candidates)
            {
                // create reservation in redis only if it not exists, like this we avoid sending multiple offers to single driver, avoiding race condition
                // NX PX redis command
                var reserved = await _db.StringSetAsync(
                    key: $"driver:{candidate.DriverId}:offer",
                    value: rideId.ToString(),
                    // TTL increased to avoid expiry of offer and ttl at exact same second
                    expiry: OfferTimeout + TimeSpan.FromSeconds(5),
                    when: When.NotExists
                );

                if (reserved)
                {
                    reservedDriverId = candidate.DriverId;
                    // stop if we send offer to one driver, by respose it is returned as closest one first
                    break;
                }
            }

            // no free or close driver found
            if (reservedDriverId is null)
            {
                await _matchFailer.FailAsync(rideId, "Nobody Free", ct);
                return;
            }

            // from here exactly one driver
            var now = DateTime.UtcNow;
            var expiresAt = now.Add(OfferTimeout);
            // start transaction after grpc call to avoid row locking
            await _unitOfWork.BeginAsync(ct);

            try
            {
                // try to mark rideMatch as Offered
                if (!await _rideMatchRepository.TryMarkOfferedAsync(rideId, reservedDriverId, expiresAt))
                {
                    _logger.LogInformation("Match {RideId} changed while offering, releasing {DriverId}", rideId, reservedDriverId);
                    // failed to mark as offered, releaseing locks
                    await ReleaseAsync(reservedDriverId, rideId);

                    return;
                }
                // INSERT OfferAttempts
                await _offerAttemptRepository.AddAsync(new OfferAttempt
                {
                    DriverId = reservedDriverId,
                    RideId = rideId,
                    ExpiresAt = expiresAt,
                    OfferedAt = now,
                });

                // offering drive event
                var evt = new DriverOffered(Guid.NewGuid(), rideId, reservedDriverId, rideMatch.PickupLat, rideMatch.PickupLng, expiresAt);
                
                // insert outbox
                await _outboxRepository.AddAsync(new OutboxMessage
                {
                    MessageId = evt.EventId,
                    Topic = Topics.DriverOffers,
                    MessageKey = reservedDriverId,
                    Type = nameof(DriverOffered),
                    Payload = JsonSerializer.Serialize(evt)
                });

                // commit
                await _unitOfWork.CommitAsync(ct);
            }
            catch (Exception)
            {
                // if anything in this transaction throws release reservation
                await ReleaseAsync(reservedDriverId, rideId);
                throw;
            }
            _logger.LogInformation("Offered ride {RideId} to {DriverId}, expires {ExpiresAt:HH:mm:ss}", rideId, reservedDriverId, expiresAt);
        }

        // release reservation from redis
        private async Task ReleaseAsync(string driverId, Guid rideId)
        {
            var key = $"driver:{driverId}:offer";
            var transaction = _db.CreateTransaction();
            transaction.AddCondition(Condition.StringEqual(key, rideId.ToString()));
            _ = transaction.KeyDeleteAsync(key);
            await transaction.ExecuteAsync();
        }
    }
}

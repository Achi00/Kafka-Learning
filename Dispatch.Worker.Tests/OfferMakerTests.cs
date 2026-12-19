using Dispatch.Worker.Reservations;
using Dispatch.Worker.RideMatches.Locations;
using Dispatch.Worker.RideMatches.Repositories;
using Dispatch.Worker.RideMatches.Services;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using Moq;
using RideHailing.BuildingBlocks.Data.Interfaces;
using RideHailing.BuildingBlocks.Outbox;
using RideHailing.Contracts.Dispatch.Offers;
using RideHailing.Contracts.Dispatch.Options;
using StackExchange.Redis;

namespace Dispatch.Worker.Tests
{
    public class OfferMakerTests
    {
        private readonly FakeTimeProvider _time = new(new DateTimeOffset(2026, 12, 19, 12, 0, 0, TimeSpan.Zero));
        private readonly Mock<IRideMatchRepository> _matches = new();
        private readonly Mock<IOfferAttemptRepository> _attempts = new();
        private readonly Mock<IDriverLocator> _locator = new();
        private readonly Mock<IDriverReservations> _reservations = new();
        private readonly Mock<IUnitOfWork> _unitOfWork = new();
        private readonly Mock<IOutboxRepository> _outbox = new();
        private readonly Mock<MatchFailed> _matchFailer = new();
        private readonly DispatchOptions _options = new();
        private readonly Mock<IConnectionMultiplexer> _redis = new();


        private OfferMaker CreateSut()
        {
            var optionsMonitor = new Mock<IOptionsMonitor<DispatchOptions>>();
            optionsMonitor.SetupGet(x => x.CurrentValue).Returns(_options);

            var matchFailer = new MatchFailer(
                _unitOfWork.Object, _matches.Object, _outbox.Object,
                _reservations.Object, _attempts.Object, _time);

            return new OfferMaker(
                _unitOfWork.Object, _matches.Object, _locator.Object, _redis.Object,
                _outbox.Object, matchFailer, _attempts.Object,
                NullLogger<OfferMaker>.Instance, _reservations.Object, _time,
                optionsMonitor.Object);
        }
    }
}

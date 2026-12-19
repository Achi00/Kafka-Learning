using Dispatch.Worker.Reservations;
using Dispatch.Worker.RideMatches.Locations;
using Dispatch.Worker.RideMatches.Repositories;
using Microsoft.Extensions.Time.Testing;
using Moq;

namespace Dispatch.Worker.Tests
{
    public class OfferMakerTests
    {
        private readonly FakeTimeProvider _time = new(new DateTimeOffset(2026, 12, 19, 12, 0, 0, TimeSpan.Zero));
        private readonly new Mock<IRideMatchRepository> _matches = new();
        private readonly new Mock<IOfferAttemptRepository> _attempts = new();
        private readonly new Mock<IDriverLocator> _locator = new();
        private readonly new Mock<IDriverReservations> _reservations = new();
    }
}

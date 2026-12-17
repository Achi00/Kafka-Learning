using RideHailing.Contracts.Dispatch;
using Trips.Worker.Trips.Handlers.Interfaces;

namespace Trips.Worker.Trips.Handlers
{
    public sealed class MatchFailedHandler : IEventHandler<MatchFailed>
    {
        public static string Consumer { get; }

        public Task HandleAsync(Guid messageId, MatchFailed evt, CancellationToken ct)
        {
            throw new NotImplementedException();
        }
    }
}

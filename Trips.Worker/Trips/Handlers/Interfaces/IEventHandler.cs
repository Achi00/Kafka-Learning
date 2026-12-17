namespace Trips.Worker.Trips.Handlers.Interfaces
{
    public interface IEventHandler<in TEvent>
    {
        Task HandleAsync(Guid messageId, TEvent evt, CancellationToken ct);
        static abstract string Consumer { get; }
    }
}

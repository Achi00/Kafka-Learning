
namespace RideHailing.BuildingBlocks.Inbox
{
    public sealed record InboxMessage(Guid MessageId, string Consumer);
}

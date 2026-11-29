namespace RideHailing.BuildingBlocks.Outbox.Options
{
    public sealed class OutboxRelayOptions
    {
        public List<TopicDefinition> Topics { get; } = [];
    }
}

using System.ComponentModel.DataAnnotations;

namespace RideHailing.BuildingBlocks.Kafka
{
    public sealed class KafkaConsumerOptions
    {
        public const string Section = "Kafka:Consumer";
        [Required] public string GroupId { get; init; } = "";
    }
}

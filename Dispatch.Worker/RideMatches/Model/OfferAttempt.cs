namespace Dispatch.Worker.RideMatches.Model
{
    // tracks who got what offer, in case of decline, expiration or idempotency, we dont offer same offer to driver who already take action towards this
    public sealed class OfferAttempt
    {
        public Guid RideId { get; set; }
        public string DriverId { get; set; }
        public DateTime OfferedAt { get; set; }
        public DateTime ExpiresAt { get; set; }
        public string? Outcome { get; set; }
        public DateTime? RespondedAt { get; set; }
    }
}

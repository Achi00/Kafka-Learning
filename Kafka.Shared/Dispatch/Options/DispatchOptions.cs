namespace RideHailing.Contracts.Dispatch.Options
{
    public sealed class DispatchOptions
    {
        public const string Section = "Dispatch";
        public TimeSpan OfferTimeout { get; init; } = TimeSpan.FromSeconds(15);
        public TimeSpan ReservationMargin { get; init; } = TimeSpan.FromSeconds(5);
        public TimeSpan AcceptGrace { get; init; } = TimeSpan.FromSeconds(2);
        public TimeSpan MatchTimeout { get; init; } = TimeSpan.FromMinutes(2);
        public double SearchRadiusKm { get; init; } = 3;
        public int CandidateLimit { get; init; } = 10;
    }
}

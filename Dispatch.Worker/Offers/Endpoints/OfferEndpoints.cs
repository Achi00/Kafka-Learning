using Microsoft.AspNetCore.Http.HttpResults;

namespace Dispatch.Worker.Offers.Endpoints
{
    public static class OfferEndpoints
    {
        public static IEndpointRouteBuilder MapRideEndpoints(this IEndpointRouteBuilder app)
        {
            var rides = app.MapGroup("/offers").WithTags("Offers");

            rides.MapPost("/{rideId:guid}/accept", AcceptOffer).WithName("AcceptOffer");

            rides.MapPost("/{rideId:guid}/decline", DeclineOffer).WithName("DeclineOffer");

            return app;
        }

        private static async Task<Created<OfferAcceptedResponse>> AcceptOffer(
            AcceptOffer command,
            CancellationToken ct)
        {
        }
        private static async Task<Results<NoContent, NotFound>> DeclineOffer(
            Guid offerId,
            DeclineOffer command,
            CancellationToken ct)
        {
        }

    }
}

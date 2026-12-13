using Dispatch.Worker.Offers.Commands;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Dispatch.Worker.Offers.Endpoints
{
    public static class OfferEndpoints
    {
        public static IEndpointRouteBuilder MapOfferEndpoints(this IEndpointRouteBuilder app)
        {
            var offers = app.MapGroup("/offers").WithTags("Offers");

            offers.MapPost("/{offerId:guid}/accept", Accept).WithName("AcceptOffer");

            offers.MapPost("/{offerId:guid}/decline", Decline).WithName("DeclineOffer");

            return app;
        }

        private static async Task<Results<NoContent, NotFound>> Accept(
            AcceptOffer command,
            AcceptOfferHandler handler,
            CancellationToken ct)
        {
        }
        private static async Task<Results<NoContent, NotFound>> Decline(
            Guid offerId,
            DeclineOffer command,
            DeclineOfferHandler handler,
            CancellationToken ct)
        {
        }

    }
}

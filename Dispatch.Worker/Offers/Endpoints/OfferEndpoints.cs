using Dispatch.Worker.Offers.Commands;
using Dispatch.Worker.Offers.Enums;
using Dispatch.Worker.Offers.Handlers;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;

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

        private static async Task<Results<NoContent, NotFound, Conflict<ProblemDetails>>> Accept(
            Guid rideId,
            AcceptOffer command,
            AcceptOfferHandler handler,
            CancellationToken ct)
        {
            var result = await handler.HandleAsync(rideId, command, ct);
            return ToHttp(result);
        }
        private static async Task<Results<NoContent, NotFound, Conflict<ProblemDetails>>> Decline(
            Guid rideId,
            DeclineOffer command,
            DeclineOfferHandler handler,
            CancellationToken ct)
        {
            var result = await handler.HandleAsync(rideId, command, ct);
            return ToHttp(result);
        }

        private static Results<NoContent, NotFound, Conflict<ProblemDetails>> ToHttp(OfferResponseResult result) =>
            result switch
            {
                OfferResponseResult.Done => TypedResults.NoContent(),
                OfferResponseResult.NotFound => TypedResults.NotFound(),
                _ => TypedResults.Conflict(new ProblemDetails { Title = "Offer is no longer available." })
            };
    }
}

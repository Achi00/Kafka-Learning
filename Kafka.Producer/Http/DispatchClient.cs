using Microsoft.AspNetCore.Mvc;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace DriverSimulator.Http
{
    public sealed class DispatchClient
    {
        private readonly IHttpClientFactory _httpClient;

        public DispatchClient(IHttpClientFactory httpClient)
        {
            _httpClient = httpClient;
        }
        public async Task AcceptOfferAsync(string rideId, string driverId, CancellationToken ct)
        {
            using var client = _httpClient.CreateClient("Dispatch");

            var payload = new { driverId };

            var response = await client.PostAsJsonAsync($"offers/{rideId}/accept", payload, ct);
            response.EnsureSuccessStatusCode();
        }
        public async Task DeclineOfferAsync(string rideId, string driverId, CancellationToken ct)
        {
            using var client = _httpClient.CreateClient("Dispatch");

            var payload = new { driverId };

            var response = await client.PostAsJsonAsync($"offers/{rideId}/decline", payload, ct);
            response.EnsureSuccessStatusCode();
        }

        private async Task<Results<NoContent, NotFound, Conflict<ProblemDetails>>> SendOfferActionAsync(
        string url, string driverId, CancellationToken ct)
        {
            using var client = _httpClientFactory.CreateClient("Dispatch");
            var payload = new { driverId };

            using var response = await client.PostAsJsonAsync(url, payload, ct);

            switch (response.StatusCode)
            {
                case HttpStatusCode.NoContent: // 204
                    return TypedResults.NoContent();

                case HttpStatusCode.NotFound: // 404
                    return TypedResults.NotFound();

                case HttpStatusCode.Conflict: // 409
                    var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>(ct)
                                  ?? new ProblemDetails { Title = "Conflict", Status = 409 };
                    return TypedResults.Conflict(problem);

                default:
                    // Throw on unexpected errors (500, 401, 400, etc.)
                    response.EnsureSuccessStatusCode();
                    throw new InvalidOperationException($"Unexpected status code: {response.StatusCode}");
            }
        }
    }
}

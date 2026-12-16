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
    }
}

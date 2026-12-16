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

            var payload = JsonSerializer.Serialize(driverId);

            var response = await client.PostAsJsonAsync($"offers/{rideId}/accept", payload, ct);
            response.EnsureSuccessStatusCode();
        }
    }
}

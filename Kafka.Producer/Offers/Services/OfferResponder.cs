using DriverSimulator.Http;
using Microsoft.Extensions.Logging;

namespace DriverSimulator.Offers.Services
{
    public sealed class OfferResponder
    {
        private readonly DispatchClient _dispatchClient;
        private readonly ILogger<OfferResponder> _logger;
    }
}

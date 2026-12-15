using System.ComponentModel.DataAnnotations;

namespace Dispatch.Worker.Offers.Commands
{
    public sealed record DeclineOffer([Required, StringLength(50)] string DriverId);
}

using System.ComponentModel.DataAnnotations;

namespace Rides.Api.Rides.Commands
{
    public sealed record CancelRide(
        [Required, StringLength(50)] string RiderId
    );
}

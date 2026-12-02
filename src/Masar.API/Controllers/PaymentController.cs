using Masar.Application.Features.Bookings.Commands.PayBooking;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Masar.API.Controllers;

[Route("api/Payments")]
[ApiController]
[Authorize(Roles = "Passenger,Admin")]
public class PaymentController(ISender sender) : ApiController
{
    [HttpPost("simulate/{bookingId:guid}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    [EndpointSummary("Simulates payment for a booking.")]
    [EndpointDescription("Marks a pending non-expired booking as Paid in the database for the current user.")]
    [EndpointName("SimulateBookingPayment")]
    public async Task<IActionResult> SimulatePayment(Guid bookingId, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new PayBookingCommand(bookingId), cancellationToken);
        return result.Match(
            _ => Ok(new { BookingId = bookingId, Status = "Paid", Message = "Payment simulated successfully." }),
            Problem);
    }
}
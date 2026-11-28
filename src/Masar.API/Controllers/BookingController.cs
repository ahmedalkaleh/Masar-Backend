using Masar.Application.Features.Bookings.Commands.CreateBooking;
using Masar.Application.Features.Bookings.Dtos;
using Masar.Application.Features.Bookings.Queries.GetBookingById;
using Masar.Application.Features.Bookings.Queries.GetPassengerBookings;
using Masar.Domain.Bookings;
using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
namespace Masar.API.Controllers
{
    [Route("api/Bookings")]
    [ApiController]
    [Authorize(Roles = "Passenger,Admin")]
    public class BookingController(ISender sender) : ApiController
    {
        [HttpPost]
        [ProducesResponseType(typeof(BookingDto), StatusCodes.Status201Created)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
        [EndpointSummary("Creates a new Booking.")]
        [EndpointDescription("Adds a new Booking to the system.")]
        [EndpointName("CreateBooking")]
        public async Task<IActionResult> CreateBooking([FromBody] CreateBookingCommand request, CancellationToken cancellationToken)
        {

            var result = await sender.Send(request, cancellationToken); 
            return result.Match(response => StatusCode(StatusCodes.Status201Created, response), Problem);
        }

        [HttpGet("passenger/{passengerId:guid}")]
        [ProducesResponseType(typeof(List<PassengerBookingSummaryDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
        [EndpointSummary("Gets all bookings for a specific passenger.")]
        [EndpointName("GetPassengerBookings")]
        public async Task<IActionResult> GetPassengerBookings(Guid passengerId, CancellationToken cancellationToken)
        {
            var result = await sender.Send(new GetPassengerBookingsQuery(passengerId), cancellationToken);
            return result.Match(response => Ok(response), Problem);
        }

        [HttpGet("{bookingId:guid}")]
        [ProducesResponseType(typeof(BookingDetailsDto), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
        [EndpointSummary("Gets detailed information for a specific booking.")]
        [EndpointName("GetBookingById")]
        public async Task<IActionResult> GetBookingById(Guid bookingId, CancellationToken cancellationToken)
        {
            var result = await sender.Send(new GetBookingByIdQuery(bookingId), cancellationToken);
            return result.Match(response => Ok(response), Problem);
        }
    }
}

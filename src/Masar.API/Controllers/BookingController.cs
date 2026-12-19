using Masar.Application.Features.Bookings.Commands.CancelBooking;
using Masar.Application.Features.Bookings.Commands.CreateBooking;
using Masar.Application.Features.Bookings.Dtos;
using Masar.Application.Features.Bookings.Queries.GetAll;
using Masar.Application.Features.Bookings.Queries.GetBookingById;
using Masar.Application.Features.Bookings.Queries.GetPassengerBookings;
using Masar.Application.Features.Trains.Dtos;
using Masar.Application.Features.Trains.Queries.GetAll;
using Masar.Domain.Bookings;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
namespace Masar.API.Controllers
{
    [Route("api/Bookings")]
    [ApiController]
    public class BookingController(ISender sender) : ApiController
    {
        [HttpPost]
        [Authorize(Roles = "Admin,Passenger")]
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

        [Authorize(Roles = "Passenger")]
        [HttpGet("Bookings/my")]
        [ProducesResponseType(typeof(List<PassengerBookingSummaryDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
        [EndpointSummary("Gets all bookings for the current passenger.")]
        [EndpointName("GetPassengerBookings")]
        public async Task<IActionResult> GetPassengerBookings(Guid passengerId, CancellationToken cancellationToken)
        {
            var result = await sender.Send(new GetPassengerBookingsQuery(), cancellationToken);
            return result.Match(response => Ok(response), Problem);
        }

        [Authorize(Roles = "Admin,Passenger")]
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


        [Authorize(Roles = "Admin,Passenger")]
        [HttpPut("{bookingId:guid}/cancel")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
        [EndpointSummary("Cancels a booking and all its active tickets.")]
        [EndpointName("CancelBooking")]
        public async Task<IActionResult> CancelBooking(
        Guid bookingId,
        CancellationToken cancellationToken)
        {
            var result = await sender.Send(
                new CancelBookingCommand(bookingId),
                cancellationToken);

            return result.Match(_ => NoContent(), Problem);
        }


        [Authorize(Roles = "Admin")]
        [HttpGet()]
        [ProducesResponseType(typeof(BookingTableDto), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
        [EndpointSummary("Retrivea all bookings")]
        [EndpointDescription("Retrivea list of all bookings registered in the system.")]
        [EndpointName("GetAllBookings")]
        public async Task<IActionResult> GetAll(CancellationToken cancellationToken)
        {
            var query = new GetAllBookingsQuery();
            var result = await sender.Send(query, cancellationToken);
            return result.Match(response => Ok(response), Problem);
        }


    }
}

using Masar.Application.Features.Seats.Commands.CreateSeat;
using Masar.Application.Features.Seats.Commands.CreateSeats;
using Masar.Application.Features.Seats.Commands.DeleteSeats;
using Masar.Application.Features.Seats.Commands.UpdateSeat;
using Masar.Application.Features.Seats.Dtos;
using Masar.Application.Features.Seats.Queries.GetAvailableSeats;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Masar.API.Controllers
{
    [Route("api/seats")]
    public class SeatsController(ISender sender) : ApiController
    {

        [Authorize(Roles = "Admin")]
        [HttpPost]
        [ProducesResponseType(typeof(SeatDto), StatusCodes.Status201Created)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
        [EndpointSummary("Creates a new Seat.")]
        [EndpointDescription("Adds a new Seat to the system.")]
        [EndpointName("CreateSeat")]
        public async Task<IActionResult> CreateSeat([FromBody] CreateSeatCommand request, CancellationToken cancellationToken)
        {
            var result = await sender.Send(request, cancellationToken);
            return result.Match(response => StatusCode(StatusCodes.Status201Created, response), Problem);
        }

        [Authorize(Roles = "Admin")]
        [HttpPut("{id:guid}")]
        [ProducesResponseType(typeof(SeatDto), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
        [EndpointSummary("Updates an existing Seat.")]
        [EndpointDescription("Updates the details of an existing Seat in the system.")]
        [EndpointName("UpdateSeat")]
        public async Task<IActionResult> UpdateSeat(Guid id, [FromBody] UpdateSeatCommand request, CancellationToken cancellationToken)
        {
            var command = new UpdateSeatCommand
            {
                SeatID = id,
                RowNumber = request.RowNumber,
                ColumnNumber = request.ColumnNumber,
                isActive = request.isActive
            };

            var result = await sender.Send(command, cancellationToken);
            return result.Match(response => Ok(response), Problem);
        }

        /// <summary>
        /// Gets the seats available for a trip between two stations.
        /// </summary>
        [HttpGet("available/{tripId:guid}/{carriageId:guid}")]
        [Authorize(Roles = "Admin,Passenger")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
        public async Task<IActionResult> GetAvailableSeats(
            [FromRoute] Guid tripId,
            [FromRoute] Guid carriageId,
            [FromQuery] Guid boardingStationId,
            [FromQuery] Guid alightingStationId,
            CancellationToken cancellationToken)
        {
            var query = new GetAvailableSeatsQuery(
                tripId,
                carriageId,
                boardingStationId,
                alightingStationId);

            var seats = await sender.Send(query, cancellationToken);

            return Ok(seats);
        }


        [Authorize(Roles = "Admin")]
        [HttpPost("{id:guid}/seats/bulk")]
        [ProducesResponseType(StatusCodes.Status201Created)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
        [EndpointSummary("Creates multiple seats in a carriage.")]
        [EndpointDescription("Creates multiple seats in the specified carriage. The operation is rejected if the carriage does not exist, the request contains duplicate positions, or any requested position is already occupied.")]
        [EndpointName("CreateSeats")]
        public async Task<IActionResult> CreateSeats(
            Guid id,
            [FromBody] CreateSeatsCommand request,
            CancellationToken cancellationToken)
        {
            var command = new CreateSeatsCommand
            {
                CarriageId = id,
                Seats = request.Seats
            };

            var result = await sender.Send(command, cancellationToken);

            return result.Match(response => Ok(response), Problem);
        }


        [Authorize(Roles = "Admin")]
        [HttpDelete("bulk")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
        [EndpointSummary("Deletes multiple seats.")]
        [EndpointDescription("Deletes the specified seats in a single operation. The operation is rejected if any seat does not exist or has active tickets.")]
        [EndpointName("DeleteSeats")]
        public async Task<IActionResult> DeleteSeats(
            [FromBody] DeleteSeatsCommand request,
            CancellationToken cancellationToken)
        {

            var command = new DeleteSeatsCommand
            {
                SeatIDs = request.SeatIDs
            };

            var result = await sender.Send(command, cancellationToken);
            return result.Match(_ => NoContent(), Problem);
        }

    }
}
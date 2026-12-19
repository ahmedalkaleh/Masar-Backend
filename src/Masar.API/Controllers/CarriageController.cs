using Masar.Application.Features.Carriages.Commands.CreateCarriage;
using Masar.Application.Features.Carriages.Commands.CreateCarriageWithSeats;
using Masar.Application.Features.Carriages.Commands.DeleteCarriage;
using Masar.Application.Features.Carriages.Commands.UpdateCarriage;
using Masar.Application.Features.Carriages.Dtos;
using Masar.Application.Features.Carriages.Queries.GetCarriageWithSeats;
using Masar.Application.Features.RouteTemplates.Commands.DeleteRouteTemplate;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Masar.API.Controllers
{
    [Route("api/Carriages")]
    public class CarriageController(ISender sender) : ApiController
    {
        [Authorize(Roles = "Admin")]
        [HttpPost]
        [ProducesResponseType(typeof(CarriageDto), StatusCodes.Status201Created)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
        [EndpointSummary("Creates a new Carriage.")]
        [EndpointDescription("Adds a new Carriage to the system.")]
        [EndpointName("CreateCarriage")]
        public async Task<IActionResult> CreateCarriage(
            [FromBody] CreateCarriageCommand request,
            CancellationToken cancellationToken)
        {
            var result = await sender.Send(request, cancellationToken);
            return result.Match(response => StatusCode(StatusCodes.Status201Created, response), Problem);
        }

        [Authorize(Roles = "Admin")]
        [HttpPost("with-seats")]
        [ProducesResponseType(typeof(CarriageDto), StatusCodes.Status201Created)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
        [EndpointSummary("Creates a new Carriage with its seats.")]
        [EndpointDescription("Adds a new Carriage to a train along with all its seats.")]
        [EndpointName("CreateCarriageWithSeats")]
        public async Task<IActionResult> CreateCarriageWithSeats(
            [FromBody] CreateCarriageWithSeatsCommand command,
            CancellationToken cancellationToken)
        {
            var result = await sender.Send(command, cancellationToken);
            return result.Match(response => StatusCode(StatusCodes.Status201Created, response), Problem);
        }

        [Authorize(Roles = "Admin")]
        [HttpPut("{id:guid}")]
        [ProducesResponseType(typeof(CarriageDto), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
        [EndpointSummary("Updates an existing Carriage.")]
        [EndpointDescription("Updates the details of an existing Carriage in the system.")]
        [EndpointName("UpdateCarriage")]
        public async Task<IActionResult> UpdateCarriage(
            Guid id,
            [FromBody] UpdateCarriageCommand request,
            CancellationToken cancellationToken)
        {
            var command = new UpdateCarriageCommand
            {
                CarriageID = id,
                TrainId = request.TrainId,
                CarriageNumber = request.CarriageNumber,
                TotalSeats = request.TotalSeats
            };

            var result = await sender.Send(command, cancellationToken);
            return result.Match(response => Ok(response), Problem);
        }

        [HttpGet("{carriageId:guid}/with-seats")]
        [Authorize(Roles = "Admin,Passenger")]
        [ProducesResponseType(typeof(CarriageWithSeatsDto), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
        [EndpointSummary("Gets a Carriage with its seats.")]
        [EndpointDescription("Retrieves a specific carriage along with all active seats inside it.")]
        [EndpointName("GetCarriageWithSeats")]
        public async Task<IActionResult> GetCarriageWithSeats(
     Guid carriageId,
     CancellationToken cancellationToken)
        {
            var result = await sender.Send(new GetCarriageWithSeatsQuery(carriageId), cancellationToken);
            return result.Match(response => Ok(response), Problem);
        }

        [Authorize(Roles = "Admin")]
        [HttpDelete("{id:guid}")]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
        [EndpointSummary("Deletes a carriage and its associated seats.")]
        [EndpointDescription("Deletes the specified carriage along with all seats associated with it.")]
        [EndpointName("DeleteCarriage")]
        public async Task<IActionResult> DeleteCarriage(Guid id, CancellationToken cancellationToken)
        {

            var command = new DeleteCarriageCommand
            {
                CarriageID = id
            };

            var result = await sender.Send(command, cancellationToken);
            return result.Match(response => Ok(response), Problem);
        }

    }
}
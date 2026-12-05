using Masar.Application.Features.Passengers.Commands.ChangePassengerPassword;
using Masar.Application.Features.Passengers.Dtos;
using Masar.Application.Features.Passengers.Queries.GetMyPassengerAccount;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Masar.API.Controllers
{

    [Authorize(Roles = "Passenger")]
    [ApiController]
    [Route("api/passengers")]
    public class PassengersController(ISender sender) : ApiController
    {
        [HttpGet("me")]
        [ProducesResponseType(typeof(PassengerAccountDto), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
        [EndpointSummary("Retrieves the current passenger's account.")]
        [EndpointDescription("Returns the account information of the currently authenticated passenger.")]
        [EndpointName("GetMyPassengerAccount")]
        public async Task<IActionResult> GetMyPassengerAccount(
            CancellationToken cancellationToken)
        {
            var query = new GetMyPassengerAccountQuery();

            var result = await sender.Send(query, cancellationToken);

            return result.Match(
                response => Ok(response),
                Problem);
        }


        [HttpPut("me/password")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
        [EndpointSummary("Changes the current passenger's password.")]
        [EndpointDescription("Changes the authenticated passenger's password after verifying the current password.")]
        [EndpointName("ChangeMyPassword")]
        public async Task<IActionResult> ChangeMyPassword(
                    [FromBody] ChangePassengerPasswordCommand command,
                    CancellationToken cancellationToken)
        {
            var result = await sender.Send(command, cancellationToken);

            return result.Match(
                _ => Ok(),
                Problem);
        }

    }

}
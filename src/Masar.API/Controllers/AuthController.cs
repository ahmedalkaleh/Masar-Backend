using Masar.Application.Features.Users.Commands.RegisterPassenger;
using Masar.Application.Features.Users.Dtos;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using System.Reflection;

namespace Masar.API.Controllers
{
    [Route("api/auth")]
    public sealed class AuthController(ISender sender) : ApiController
    {
        [HttpPost("register/passenger")]
        [ProducesResponseType(typeof(UserDto), StatusCodes.Status201Created)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
        [EndpointSummary("Creates a new passenger.")]
        [EndpointDescription("Adds a new passenger account to the system with Identity integration.")]
        [EndpointName("RegisterPassenger")]
        public async Task<IActionResult> RegisterPassenger([FromBody] RegisterPassengerCommand request, CancellationToken cancellationToken)
        {
            var command = new RegisterPassengerCommand
            {
                Person = request.Person,
                Username = request.Username,
                Password = request.Password,
            };

            var result = await sender.Send(command, cancellationToken);
            return result.Match(response => StatusCode(StatusCodes.Status201Created, response), Problem);
        }

        

    }
}
using Masar.Application.Features.Users.Commands.ChangeUserStatus;
using Masar.Application.Features.Users.Commands.CreateUser;
using Masar.Application.Features.Users.Commands.DeleteUser;
using Masar.Application.Features.Users.Commands.UpdateUser;
using Masar.Application.Features.Users.Dtos;
using Masar.Application.Features.Users.Queries.GetAll;
using Masar.Application.Features.Users.Queries.GetById;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Masar.API.Controllers
{
    [Route("api/users")]
    [Authorize(Roles = "Admin")]
    public sealed class UsersController(ISender sender) : ApiController
    {
        [HttpPost]
        [ProducesResponseType(typeof(UserDto), StatusCodes.Status201Created)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
        [EndpointSummary("Creates a new user.")]
        [EndpointDescription("Adds a new user account to the system with Identity integration.")]
        [EndpointName("CreateUser")]
        public async Task<IActionResult> CreateUser([FromBody] CreateUserCommand request, CancellationToken cancellationToken)
        {
            var command = new CreateUserCommand
            {
                Person = request.Person,
                Username = request.Username,
                Password = request.Password,
                Role = request.Role
            };

            var result = await sender.Send(command, cancellationToken);
            return result.Match(response => StatusCode(StatusCodes.Status201Created, response), Problem);
        }

        [HttpPut("{id:guid}")]
        [ProducesResponseType(typeof(UserDto), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
        [EndpointSummary("Updates an existing user.")]
        [EndpointDescription("Updates user details and updates the password in Identity if provided.")]
        [EndpointName("UpdateUser")]
        public async Task<IActionResult> UpdateUser(Guid id, [FromBody] UpdateUserCommand request, CancellationToken cancellationToken)
        {
            var command = new UpdateUserCommand{
                Id = id,
                PersonId = request.PersonId,
                Username = request.Username,
                NewPassword = request.NewPassword,
                Role = request.Role
            };

            var result = await sender.Send(command, cancellationToken);
            return result.Match(response => Ok(response), Problem);
        }


        [HttpPut("{id:guid}/status")]
        [ProducesResponseType(typeof(UserDto), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
        [EndpointSummary("Change User Status.")]
        [EndpointDescription("Updates the operational Status of an existing User in the system.")]
        [EndpointName("ChangeUserStatus")]
        public async Task<IActionResult> ChangeUserStatus(Guid id, [FromBody] ChangeUserStatusCommand request, CancellationToken cancellationToken)
        {
            var command = new ChangeUserStatusCommand
            {
                UserID = id,
                Status = request.Status
            };

            var result = await sender.Send(command, cancellationToken);
            return result.Match(response => Ok(response), Problem);
        }
        [Authorize(Roles = "Admin,Staff,Passenger")]
        [HttpGet("{id:guid}")]
        [ProducesResponseType(typeof(UserDetailsDto), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
        [EndpointSummary("Retrive user by Id.")]
        [EndpointDescription("Fetches detailed information for a specific user using its unique identifier.")]
        [EndpointName("GetUserById")]
        public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
        {
            var query = new GetUserByIdQuery(id);
            var result = await sender.Send(query, cancellationToken);
            return result.Match(response => Ok(response), Problem);
        }

        [HttpGet()]
        [ProducesResponseType(typeof(UserSummaryDto), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
        [EndpointSummary("Retrivea all users")]
        [EndpointDescription("Retrivea list of all users registered in the system.")]
        [EndpointName("GetAllUsers")]
        public async Task<IActionResult> GetAll(CancellationToken cancellationToken)
        {
            var query = new GetAllUsersQuery();
            var result = await sender.Send(query, cancellationToken);
            return result.Match(response => Ok(response), Problem);
        }


        [HttpDelete("{id:guid}")]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
        [EndpointSummary("Deletes an existing User.")]
        [EndpointDescription("Deletes an existing User in the system.")]
        [EndpointName("DeleteUser")]
        public async Task<IActionResult> DeleteUser(Guid id, CancellationToken cancellationToken)
        {
            var command = new DeleteUserCommand(
                UserID: id);


            var result = await sender.Send(command, cancellationToken);
            return result.Match(response => Ok(response), Problem);
        }

    }
}
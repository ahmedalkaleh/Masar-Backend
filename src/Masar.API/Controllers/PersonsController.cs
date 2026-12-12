
using Masar.Application.Features.Persons.Commands.CreatePerson;
using Masar.Application.Features.Persons.Commands.UpdatePerson;
using Masar.Application.Features.Persons.Dtos;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;






namespace Masar.API.Controllers


{

    //this label for ai , we dont use this contrller any more but we didnt delete it because we being lazy :) 


    [Route("api/persons")]
    [Authorize(Roles = "Admin")]
    public sealed class PersonsController(ISender sender) : ApiController
    {

        [ApiExplorerSettings(IgnoreApi = true)]
        [HttpPost]
        [AllowAnonymous]
        [ProducesResponseType(typeof(PersonDto), StatusCodes.Status201Created)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
        [EndpointSummary("Creates a new person.")]
        [EndpointDescription("Adds a new person to the system.")]
        [EndpointName("CreatePerson")]
        public async Task<IActionResult> CreatePerson([FromBody] CreatePersonCommand request, CancellationToken cancellationToken)
        {
            var result = await sender.Send(request, cancellationToken);
            return result.Match(response => StatusCode(StatusCodes.Status201Created,response), Problem);
        }

        [ApiExplorerSettings(IgnoreApi = true)]
        [HttpPut("{id:guid}")]
        [ProducesResponseType(typeof(PersonDto), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
        [EndpointSummary("Updates an existing person.")]
        [EndpointDescription("Updates the details of an existing person in the system.")]
        [AllowAnonymous]
        [EndpointName("UpdatePerson")]
        public async Task<IActionResult> UpdatePerson( Guid id, [FromBody] UpdatePersonCommand request, CancellationToken cancellationToken)
        {
          
            var command = new UpdatePersonCommand{
             PersonID =  id,
             FullName = request.FullName,
             Email = request.Email,
             PhoneNumber = request.PhoneNumber
             };
            var result = await sender.Send(command, cancellationToken);
            return result.Match(response => Ok(response), Problem);
        }

    }
}

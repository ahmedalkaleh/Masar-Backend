using Masar.Application.Features.Tickets.Commands.CancelTicket;
using Masar.Application.Features.Tickets.Commands.VerifyTicketBoarding;
using Masar.Application.Features.Tickets.Dtos;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Masar.API.Controllers;

[Route("api/Tickets")]
[ApiController]
[Authorize]
public class TicketsController(ISender sender) : ApiController
{
    [HttpPost("verify-boarding")]
    [Authorize(Roles = "Admin,Staff")]
    [ProducesResponseType(typeof(VerifyBoardingResultDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    [EndpointSummary("Verifies a ticket QR hash during train boarding.")]
    [EndpointDescription("Validates QR signature, checks payment status, prevents duplicate boarding, and marks ticket as boarded.")]
    [EndpointName("VerifyTicketBoarding")]
    public async Task<IActionResult> VerifyBoarding(
        [FromBody] VerifyTicketBoardingCommand command,
        CancellationToken cancellationToken)
    {
        var result = await sender.Send(command, cancellationToken);
        return result.Match(response => Ok(response), Problem);
    }


    [Authorize(Roles = "Admin,Passenger")]
    [HttpPut("{ticketId:guid}/cancel")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    [EndpointSummary("Cancels a single ticket.")]
    [EndpointName("CancelTicket")]
    public async Task<IActionResult> CancelTicket(
    Guid ticketId,
    CancellationToken cancellationToken)
    {
        var result = await sender.Send(
            new CancelTicketCommand(ticketId),
            cancellationToken);

        return result.Match(_ => NoContent(), Problem);
    }

}
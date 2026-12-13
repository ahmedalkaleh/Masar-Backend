using Masar.Application.Features.Trips.Dtos;
using Masar.Application.Features.Trips.Queries.GetStaffTrips;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Masar.API.Controllers
{
    [Authorize(Roles = "Staff")]
    [ApiController]
    [Route("api/accounts")]
    public class StaffController(ISender sender) : ApiController
    {
        [HttpGet("me/trips")]
        [ProducesResponseType(typeof(List<TripSummaryDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
        [EndpointSummary("Retrieves the current staff member's trips.")]
        [EndpointDescription("Returns all trips assigned to the currently authenticated staff member.")]
        [EndpointName("GetMyStaffTrips")]
        public async Task<IActionResult> GetMyTrips(
        CancellationToken cancellationToken)
        {
            var query = new GetStaffTripsQuery();

            var result = await sender.Send(query, cancellationToken);

            return result.Match(
                response => Ok(response),
                Problem);
        }
    }


}
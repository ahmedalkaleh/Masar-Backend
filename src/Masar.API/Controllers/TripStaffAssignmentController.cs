using Masar.Application.Features.TripStaffAssignments.Dtos;
using Masar.Application.Features.TripStaffAssignments.Queries.GetTripStaff;
using Masar.Application.Features.TripStaffAssignments.Queries.GetUnassignedStaffForTrip;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Masar.API.Controllers
{
    [Route("api/TripStaffAssignments")]
    //[Authorize(Roles = "Admin")]
    public class TripStaffAssignmentController(ISender sender) : ApiController
    {

        [HttpGet("{id:guid}/staff")]
        [ProducesResponseType(typeof(List<StaffDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
        [EndpointSummary("Retrieves staff assigned to a trip.")]
        [EndpointDescription("Fetches the list of staff members currently assigned to a specific trip using its unique identifier.")]
        [EndpointName("GetTripStaff")]
        public async Task<IActionResult> GetTripStaff(Guid id, CancellationToken cancellationToken)
        {
            var query = new GetTripStaffQuery(id);
            var result = await sender.Send(query, cancellationToken);
            return result.Match(response => Ok(response), Problem);
        }


        [HttpGet("{id:guid}/available-staff")]
        [ProducesResponseType(typeof(List<StaffDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
        [EndpointSummary("Retrieves staff available for assignment to a trip.")]
        [EndpointDescription("Fetches staff members who are not currently assigned to the specified trip, allowing them to be selected for assignment.")]
        [EndpointName("GetUnassignedStaffForTrip")]
        public async Task<IActionResult> GetUnassignedStaffForTrip(Guid id, CancellationToken cancellationToken)
        {
            var query = new GetUnassignedStaffForTripQuery(id);
            var result = await sender.Send(query, cancellationToken);
            return result.Match(response => Ok(response), Problem);
        }

    }


}
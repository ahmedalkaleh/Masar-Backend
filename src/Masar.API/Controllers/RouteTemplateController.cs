using Masar.Application.Features.RouteSegments.Dtos;
using Masar.Application.Features.RouteSegments.Queries.GetById;
using Masar.Application.Features.RouteTemplates.Commands.CreateRouteTemplate;
using Masar.Application.Features.RouteTemplates.Commands.DeleteRouteTemplate;
using Masar.Application.Features.RouteTemplates.Dtos;
using Masar.Application.Features.RouteTemplates.Queries.GetAll;
using Masar.Application.Features.RouteTemplates.Queries.GetById;
using Masar.Application.Features.RouteTemplates.Queries.GetRouteTemplateStops;
using Masar.Application.Features.Stations.Commands.DeleteStation;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.AspNetCore.Mvc;

namespace Masar.API.Controllers
{
    [Route("api/RouteTemplates")]
    [Authorize(Roles = "Admin")]
    public class RouteTemplateController(ISender sender) : ApiController
    {
        [HttpPost]
        [ProducesResponseType(typeof(RouteTemplateDto), StatusCodes.Status201Created)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
        [EndpointSummary("Creates a new RouteTemplate.")]
        [EndpointDescription("Adds a new RouteTemplate to the system.")]
        [EndpointName("CreateRouteTemplate")]
        public async Task<IActionResult> CreateRouteTemplate([FromBody] CreateRouteTemplateCommand request, CancellationToken cancellationToken)
        {
            var result = await sender.Send(request, cancellationToken);
            return result.Match(response => StatusCode(StatusCodes.Status201Created, response), Problem);
        }

        [HttpGet("{id:guid}")]
        [Authorize(Roles = "Admin,Passenger,Staff")]
        [ProducesResponseType(typeof(RouteTemplateDto), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
        [EndpointSummary("Retrive route template by Id.")]
        [EndpointDescription("Fetches detailed information for a specific route template using its unique identifier.")]
        [EndpointName("GetRouteTemplateById")]
        public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
        {
            var query = new GetRouteTemplateByIdQuery(id);
            var result = await sender.Send(query, cancellationToken);
            return result.Match(response => Ok(response), Problem);
        }

        [HttpGet()]
        [Authorize(Roles = "Admin,Passenger,Staff")]
        [ProducesResponseType(typeof(RouteTemplateDto), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
        [EndpointSummary("Retrivea all route templates")]
        [EndpointDescription("Retrivea list of all route templates registered in the system.")]
        [EndpointName("GetAllRouteTemplates")]
        public async Task<IActionResult> GetAll(CancellationToken cancellationToken)
        {
            var query = new GetAllRouteTemplatesQuery();
            var result = await sender.Send(query, cancellationToken);
            return result.Match(response => Ok(response), Problem);
        }


        [HttpDelete("{id:guid}")]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
        [EndpointSummary("Deletes an existing RouteTemplate.")]
        [EndpointDescription("Deletes an existing RouteTemplate in the system.")]
        [EndpointName("DeleteRouteTemplate")]
        public async Task<IActionResult> DeleteRouteTemplate(Guid id, CancellationToken cancellationToken)
        {

            var command = new DeleteRouteTemplateCommand
            {
                RouteTemplateID = id
            };

            var result = await sender.Send(command, cancellationToken);
            return result.Match(response => Ok(response), Problem);
        }


        [HttpGet("{routeTemplateId:guid}/stops")]
        [ProducesResponseType(typeof(List<RouteTemplateStopDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [EndpointSummary("Get route template stops")]
        [EndpointDescription("Returns all stops of a route template ordered by stop order.")]
        public async Task<IActionResult> GetRouteTemplateStops(
        Guid routeTemplateId,
        CancellationToken ct)
        {
            var result = await sender.Send(
                new GetRouteTemplateStopsQuery(routeTemplateId), ct);

            return result.Match(response => Ok(response), Problem);
        }


    }
}
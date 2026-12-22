using Masar.Application.Common.Interfaces;
using Masar.Application.Features.RouteTemplates.Dtos;
using Masar.Domain.Common.Results;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Masar.Application.Features.RouteTemplates.Queries.GetRouteTemplateStops;

public sealed class GetRouteTemplateStopsQueryHandler(
    IAppDbContext context,
    ILogger<GetRouteTemplateStopsQueryHandler> logger)
    : IRequestHandler<GetRouteTemplateStopsQuery, Result<List<RouteTemplateStopQueryDto>>>
{
    public async Task<Result<List<RouteTemplateStopQueryDto>>> Handle(
        GetRouteTemplateStopsQuery query,
        CancellationToken ct)
    {
        var routeExists = await context.RouteTemplates
            .AnyAsync(
                r => r.Id == query.RouteTemplateId,
                ct);

        if (!routeExists)
        {
            logger.LogWarning(
                "Route template '{RouteTemplateId}' was not found.",
                query.RouteTemplateId);

            return Error.NotFound(
                "RouteTemplate.NotFound",
                "The specified route template was not found.");
        }

        var stops = await context.RouteTemplateStops
            .Where(rs =>
                rs.RouteTemplateId == query.RouteTemplateId)
            .OrderBy(rs => rs.StopOrder)
            .Select(rs => new RouteTemplateStopQueryDto
            {
                StationId = rs.StationId,
                StationName = rs.Station.NameAr,
                StopOrder = rs.StopOrder
            })
            .ToListAsync(ct);

        return stops;
    }
}
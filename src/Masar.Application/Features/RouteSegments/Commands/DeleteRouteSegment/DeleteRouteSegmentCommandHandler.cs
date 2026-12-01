using Masar.Application.Common.Interfaces;
using Masar.Domain.Common.Results;
using Masar.Domain.Common.Results.Abstractions;
using Masar.Domain.RouteSegments;
using Masar.Domain.Stations;
using Masar.Domain.Trips;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Security.AccessControl;
using System.Text;

namespace Masar.Application.Features.RouteSegments.Commands.DeleteRouteSegment
{
    public class DeleteRouteSegmentCommandHandler(IAppDbContext context, ILogger<DeleteRouteSegmentCommandHandler> logger) : IRequestHandler<DeleteRouteSegmentCommand, Result<Deleted>>
    {
        public readonly IAppDbContext _context = context;
        public readonly ILogger<DeleteRouteSegmentCommandHandler> _logger = logger;

        public async Task<Result<Deleted>> Handle(DeleteRouteSegmentCommand request, CancellationToken cancellationToken)
        {
            var routeSegment = await _context.RouteSegments.FirstOrDefaultAsync(x => x.Id == request.RouteSegmentID, cancellationToken);
            if (routeSegment == null)
            {
                _logger.LogWarning("Delete RouteSegment aborted. RouteSegment with id {RouteSegmentId} not found.", request.RouteSegmentID);
                return RouteSegmentErrors.RouteSegmentNotFound;
            }



            var query = _context.Trips.Where(x => x.Status == TripStatus.OnTheWay || x.Status == TripStatus.Scheduled)
                .Select(x => new {x.OriginStationId, x.DestinationStationId, AllStationIdsOfTripStop = x.TripStops.Select(x => x.StationId) });

            if(await query.AnyAsync(x => (x.OriginStationId == routeSegment.FirstStationId || x.DestinationStationId == routeSegment.FirstStationId || x.AllStationIdsOfTripStop.Contains(routeSegment.FirstStationId)) &&
                                         (x.OriginStationId == routeSegment.SecondStationId || x.DestinationStationId == routeSegment.SecondStationId || x.AllStationIdsOfTripStop.Contains(routeSegment.SecondStationId))))
            {
                _logger.LogWarning("Delete RouteSegment aborted. RouteSegment with id '{RouteSegmentId}' ({FirstStationId} -> {SecondStationId}) is in use by an active (OnTheWay) or scheduled trip.", routeSegment.Id, routeSegment.FirstStationId, routeSegment.SecondStationId);
                return Error.Conflict("RouteSegment.InUseByActiveTrip", "RouteSegment cannot be deleted while it is part of an active (OnTheWay) or scheduled trip.");

            }


            var deletedRouteSegmentResult = routeSegment.Delete();

            if (deletedRouteSegmentResult.IsError)
            {
                return deletedRouteSegmentResult.Errors;
            }

            await _context.SaveChangesAsync(cancellationToken);
            _logger.LogInformation("RouteSegment with id {RouteSegmentId} deleted successfully.", request.RouteSegmentID);

            return Result.Deleted;

        }

    }
}

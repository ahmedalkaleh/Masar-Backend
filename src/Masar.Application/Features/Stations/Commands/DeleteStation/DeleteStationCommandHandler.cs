using Masar.Application.Common.Interfaces;
using Masar.Application.Features.RouteSegments.Commands.UpdateRouteSegment;
using Masar.Application.Features.Stations.Commands.CreateStation;
using Masar.Application.Features.Stations.Dtos;
using Masar.Domain.Common.Results;
using Masar.Domain.Stations;
using Masar.Domain.Trips;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Text;

namespace Masar.Application.Features.Stations.Commands.DeleteStation
{
    public class DeleteStationCommandHandler(IAppDbContext context, ILogger<DeleteStationCommandHandler> logger) : IRequestHandler<DeleteStationCommand, Result<Deleted>>
    {
        private readonly IAppDbContext _context = context;
        private readonly ILogger<DeleteStationCommandHandler> _logger = logger;

        public async Task<Result<Deleted>> Handle(DeleteStationCommand request, CancellationToken cancellationToken)
        {
            var station = await _context.Stations.FirstOrDefaultAsync(x => x.Id == request.StationID, cancellationToken);
            if (station == null)
            {
                _logger.LogWarning("Delete Station aborted. Station with id {StationId} not found.", request.StationID);
                return StationErrors.StationNotFound;
            }


            var query = _context.Trips.Where(x => x.Status == TripStatus.OnTheWay || x.Status == TripStatus.Scheduled)
                .Select(x => new { x.OriginStationId, x.DestinationStationId, AllStationIdsOfTripStop = x.TripStops.Select(x => x.StationId)});

            if (await query.AnyAsync(x => x.OriginStationId == request.StationID || x.DestinationStationId == request.StationID || x.AllStationIdsOfTripStop.Any(x => x == request.StationID)))
            {
                _logger.LogWarning("Delete Station aborted. Station with id {TrainId} is referenced by an active (OnTheWay) or scheduled trip.", request.StationID);
                return Error.Conflict("Station.InUseByActiveTrip", "Station cannot be deleted while it is part of an active (OnTheWay) or scheduled trip.");

            }




            var deletedStationResult = station.Delete();
            
            if (deletedStationResult.IsError)
            {
                return deletedStationResult.Errors;
            }

            await _context.SaveChangesAsync(cancellationToken);
            _logger.LogInformation("Station with id {StationId} deleted successfully.", station.Id);
            return Result.Deleted;

        }
    }
}

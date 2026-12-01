using Masar.Application.Common.Interfaces;
using Masar.Application.Features.RouteSegments.Commands.DeleteRouteSegment;
using Masar.Application.Features.Trips.Commands.CancelTrip;
using Masar.Domain.Common.Results;
using Masar.Domain.Trips;
using Masar.Domain.Trains;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Text;

namespace Masar.Application.Features.Trains.Commands.DeleteTrain
{
    public class DeleteTrainCommandHandler(IAppDbContext context, ILogger<DeleteTrainCommandHandler> logger) : IRequestHandler<DeleteTrainCommand, Result<Deleted>>
    {
        private readonly IAppDbContext _context = context;
        private readonly ILogger<DeleteTrainCommandHandler> _logger = logger;

        public async Task<Result<Deleted>> Handle(DeleteTrainCommand request, CancellationToken cancellationToken)
        {
            var train = await _context.Trains.FirstOrDefaultAsync(x => x.Id == request.TrainID, cancellationToken);
            if (train == null)
            {
                _logger.LogWarning("Delete Train aborted. Train with id {TrainId} not found.", request.TrainID);
                return TrainErrors.TrainNotFound;
            }

            if(await _context.Trips.AnyAsync(x => x.TrainId == request.TrainID && (x.Status == TripStatus.OnTheWay || x.Status == TripStatus.Scheduled)))
            {
                _logger.LogWarning("Delete Train aborted. Train with id {TrainId} has an active (OnTheWay) or scheduled trip.", request.TrainID);
                return Error.Conflict("Train.HasActiveOrScheduledTrip", "Train cannot be deleted while it is on the way or scheduled trip.");
            }


            var deletedTrainResult = train.Delete();

            if (deletedTrainResult.IsError)
            {
                return deletedTrainResult.Errors;
            }

            await _context.SaveChangesAsync(cancellationToken);
            _logger.LogInformation("RouteSegment with id {RouteSegmentId} deleted successfully.", request.TrainID);

            return Result.Deleted;

        }

    }
}

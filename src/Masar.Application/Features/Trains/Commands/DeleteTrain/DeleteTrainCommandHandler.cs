using Masar.Application.Common.Interfaces;
using Masar.Application.Features.RouteSegments.Commands.DeleteRouteSegment;
using Masar.Application.Features.Trips.Commands.CancelTrip;
using Masar.Domain.Common.Results;
using Masar.Domain.Tickets;
using Masar.Domain.Trains;
using Masar.Domain.Trips;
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

        public async Task<Result<Deleted>> Handle(
    DeleteTrainCommand request,
    CancellationToken cancellationToken)
        {
            var train = await _context.Trains
                .Include(x => x.Carriages)
                    .ThenInclude(x => x.Seats)
                        .ThenInclude(x => x.Tickets)
                .FirstOrDefaultAsync(
                    x => x.Id == request.TrainID,
                    cancellationToken);

            if (train is null)
            {
                _logger.LogWarning(
                    "Delete train aborted: Train '{TrainId}' was not found.",
                    request.TrainID);

                return TrainErrors.TrainNotFound;
            }

            // Check whether the train has active or scheduled trips.
            var hasActiveOrScheduledTrips = await _context.Trips
                .AnyAsync(
                    x => x.TrainId == train.Id &&
                         (x.Status == TripStatus.OnTheWay ||
                          x.Status == TripStatus.Scheduled),
                    cancellationToken);

            if (hasActiveOrScheduledTrips)
            {
                _logger.LogWarning(
                    "Delete train aborted: Train '{TrainId}' has one or more trips that are currently on the way or scheduled.",
                    train.Id);

                return Error.Conflict(
                    "Train.HasActiveOrScheduledTrips",
                    "Cannot delete this train because it has trips that are currently on the way or scheduled.");
            }

            // Check whether any seat in the train has an active ticket.
            var hasActiveTickets = train.Carriages
                .SelectMany(carriage => carriage.Seats)
                .Any(seat => seat.Tickets.Any(ticket =>
                    !ticket.IsDelete &&
                    (ticket.Status == TicketStatus.Pending ||
                     ticket.Status == TicketStatus.Confirmed || ticket.Status == TicketStatus.Used)));

            if (hasActiveTickets)
            {
                _logger.LogWarning(
                    "Delete train aborted: Train '{TrainId}' has one or more seats associated with active tickets.",
                    train.Id);

                return Error.Conflict(
                    "Train.HasActiveTickets",
                    "Cannot delete this train because one or more of its seats have active tickets.");
            }

            // Soft-delete all carriages and their seats.
            foreach (var carriage in train.Carriages)
            {
                var deleteCarriageResult = carriage.Delete();

                if (deleteCarriageResult.IsError)
                {
                    _logger.LogWarning(
                        "Delete train aborted: Failed to delete Carriage '{CarriageId}' belonging to Train '{TrainId}'.",
                        carriage.Id,
                        train.Id);

                    return deleteCarriageResult.Errors;
                }

                foreach (var seat in carriage.Seats)
                {
                    var deletSeatResult = carriage.Delete();

                    if (deletSeatResult.IsError)
                    {
                        _logger.LogWarning(
                            "Delete train aborted: Failed to delete Seat '{SeatId}' belonging to Carriage '{CarriageId}'.",
                            seat.Id,
                            carriage.Id);

                        return deletSeatResult.Errors;
                    }
                }
            }

            // Soft-delete the train.
            var deleteTrainResult = train.Delete();

            if (deleteTrainResult.IsError)
            {
                _logger.LogWarning(
                    "Delete train aborted: Domain validation failed for Train '{TrainId}'.",
                    train.Id);

                return deleteTrainResult.Errors;
            }

            await _context.SaveChangesAsync(cancellationToken);

            _logger.LogInformation(
                "Train '{TrainId}' and its associated carriages and seats were deleted successfully.",
                train.Id);

            return Result.Deleted;
        }

    }
}

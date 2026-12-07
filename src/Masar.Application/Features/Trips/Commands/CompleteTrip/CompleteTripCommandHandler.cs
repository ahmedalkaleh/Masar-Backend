using Masar.Application.Common.Interfaces;
using Masar.Domain.Common.Results;
using Masar.Domain.Trips;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Masar.Application.Features.Trips.Commands.CompleteTrip
{

    public class CompleteTripCommandHandler(
        IAppDbContext context,
        ILogger<CompleteTripCommandHandler> logger)
        : IRequestHandler<CompleteTripCommand, Result<Updated>>
    {
        private readonly IAppDbContext _context = context;
        private readonly ILogger<CompleteTripCommandHandler> _logger = logger;

        public async Task<Result<Updated>> Handle(
            CompleteTripCommand command,
            CancellationToken ct)
        {
            if (command.TripId == Guid.Empty)
            {
                return Error.Validation(
                    "Trip.Id.Required",
                    "Trip ID is required.");
            }

            var trip = await _context.Trips
                .FirstOrDefaultAsync(
                    t => t.Id == command.TripId && !t.IsDelete,
                    ct);

            if (trip is null)
            {
                _logger.LogWarning(
                    "Complete trip aborted: Trip '{TripId}' not found.",
                    command.TripId);

                return TripErrors.TripNotFound;
            }

            if (trip.Status == TripStatus.Completed)
            {
                _logger.LogWarning(
                    "Complete trip aborted: Trip '{TripId}' is already completed.",
                    command.TripId);

                return Error.Conflict(
                    "Trip.AlreadyCompleted",
                    "Trip is already completed.");
            }

            if (trip.Status == TripStatus.Cancelled)
            {
                _logger.LogWarning(
                    "Complete trip aborted: Cancelled trip '{TripId}' cannot be completed.",
                    command.TripId);

                return Error.Conflict(
                    "Trip.CancelledCannotBeCompleted",
                    "Cancelled trips cannot be completed.");
            }

            if (trip.Status == TripStatus.Scheduled)
            {
                _logger.LogWarning(
                    "Complete trip aborted: Scheduled trip '{TripId}' has not started yet.",
                    command.TripId);

                return Error.Conflict(
                    "Trip.NotStarted",
                    "Trip has not started yet and cannot be completed.");
            }

            if (trip.Status != TripStatus.OnTheWay)
            {
                _logger.LogWarning(
                    "Complete trip aborted: Trip '{TripId}' has invalid status '{Status}'.",
                    command.TripId,
                    trip.Status);

                return Error.Conflict(
                    "Trip.InvalidStatusForComplete",
                    "Only trips that are currently on the way can be completed.");
            }

            DateTime currentTime = DateTime.UtcNow;

            if (trip.DepartureTime > currentTime)
            {
                _logger.LogWarning(
                    "Complete trip aborted: Trip '{TripId}' departure time has not been reached.",
                    command.TripId);

                return Error.Conflict(
                    "Trip.DepartureTimeNotReached",
                    "Trip cannot be completed before its departure time.");
            }

            if (trip.EstimatedArrivalTime > currentTime)
            {
                _logger.LogWarning(
                    "Complete trip aborted: Trip '{TripId}' estimated arrival time has not been reached.",
                    command.TripId);

                return Error.Conflict(
                    "Trip.ArrivalTimeNotReached",
                    "Trip cannot be completed before its estimated arrival time.");
            }


            var tripWithBookings = await _context.Trips.Include(x => x.Bookings).ThenInclude(x => x.Tickets)
                .FirstAsync(x => x.Id == command.TripId, ct);

            foreach (var book in tripWithBookings.Bookings)
            {
                foreach (var ticket in book.Tickets)
                {
                    var arrivedTicketResult = ticket.TicketArrived();

                    if(arrivedTicketResult.IsError)
                    {
                        return arrivedTicketResult.Errors;
                    }
                }

            }


            trip.Complete();

            await _context.SaveChangesAsync(ct);

            _logger.LogInformation(
                "Trip '{TripId}' completed successfully.",
                trip.Id);

            return Result.Updated;
        }
    }
}


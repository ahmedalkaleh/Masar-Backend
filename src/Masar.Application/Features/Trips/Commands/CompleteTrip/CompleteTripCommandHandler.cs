using Masar.Application.Common.Interfaces;
using Masar.Domain.Common.Results;
using Masar.Domain.Tickets;
using Masar.Domain.Trips;
using Masar.Domain.Users;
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
                .Include(x => x.Train)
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



            await using var transaction =
                await _context.Database.BeginTransactionAsync(ct);

            try
            {
                // Complete the trip.
                var tripCompletedResult = trip.Complete();

                if (tripCompletedResult.IsError)
                {
                    await transaction.RollbackAsync(ct);
                    return tripCompletedResult.Errors;
                }

                var result = trip.Train.ChangeCurrentStation(trip.DestinationStationId);

                if (result.IsError)
                {
                    await transaction.RollbackAsync(ct);
                    return result.Errors;
                }

                // Update all tickets directly in the database.
                await _context.Tickets
                    .Where(t =>
                        t.Booking.TripId == trip.Id &&
                        !t.IsDelete)
                    .ExecuteUpdateAsync(
                        setters => setters.SetProperty(
                            t => t.Status,
                            TicketStatus.Arrived),
                        ct);


                // Save tracked changes.
                await _context.SaveChangesAsync(ct);

                // Commit transaction.
                await transaction.CommitAsync(ct);

                _logger.LogInformation(
                    "Trip '{TripId}' and its tickets completed successfully.",
                    trip.Id);

                return Result.Updated;
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync(CancellationToken.None);

                _logger.LogError(
                    ex,
                    "Failed to complete trip '{TripId}'. Transaction rolled back.",
                    trip.Id);

                throw;
            }

        }
    }
}


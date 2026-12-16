using Masar.Application.Common.Interfaces;
using Masar.Domain.Common.Results;
using Masar.Domain.Tickets;
using Masar.Domain.Trips;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Masar.Application.Features.Trips.Commands.CancelTrip;

public class CancelTripCommandHandler(
    IAppDbContext context,
    ILogger<CancelTripCommandHandler> logger)
    : IRequestHandler<CancelTripCommand, Result<Updated>>
{
    private readonly IAppDbContext _context = context;
    private readonly ILogger<CancelTripCommandHandler> _logger = logger;

    public async Task<Result<Updated>> Handle(CancelTripCommand command, CancellationToken ct)
    {
        if (command.TripId == Guid.Empty)
        {
            return Error.Validation("Trip.Id.Required", "Trip ID is required.");
        }

        var trip = await _context.Trips
            .FirstOrDefaultAsync(t => t.Id == command.TripId && !t.IsDelete, ct);

        if (trip is null)
        {
            _logger.LogWarning("Cancel trip aborted: Trip '{TripId}' not found.", command.TripId);
            return TripErrors.TripNotFound;
        }

        if (trip.Status == TripStatus.Cancelled)
        {
            _logger.LogWarning("Cancel trip aborted: Trip '{TripId}' is already cancelled.", command.TripId);
            return Error.Conflict("Trip.AlreadyCancelled", "Trip is already cancelled.");
        }

        if (trip.Status == TripStatus.Completed)
        {
            _logger.LogWarning("Cancel trip aborted: Completed trip '{TripId}' cannot be cancelled.", command.TripId);
            return Error.Conflict("Trip.CompletedCannotBeCancelled", "Completed trips cannot be cancelled.");
        }

        if (trip.Status == TripStatus.OnTheWay)
        {
            _logger.LogWarning(
                "Cancel trip aborted: Trip '{TripId}' is already on the way and cannot be cancelled.",
                command.TripId);

            return Error.Conflict(
                "Trip.AlreadyStartedCannotBeCancelled",
                "A trip that has already started cannot be cancelled.");
        }
        
        // مسموح فقط إذا كانت Scheduled
        if (trip.Status != TripStatus.Scheduled)
        {
            return Error.Conflict("Trip.InvalidStatusForCancellation", "Trip status does not allow cancellation.");
        }


        await using var transaction =
            await _context.Database.BeginTransactionAsync(ct);

        try
        {
            // Complete the trip.
            var tripCompletedResult = trip.Cancel();

            if (tripCompletedResult.IsError)
            {
                await transaction.RollbackAsync(ct);
                return tripCompletedResult.Errors;
            }

            // Update all tickets directly in the database.
            await _context.Tickets
                .Where(t =>
                    t.Booking.TripId == trip.Id &&
                    !t.IsDelete)
                .ExecuteUpdateAsync(
                    setters => setters.SetProperty(
                        t => t.Status,
                        TicketStatus.Cancelled),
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
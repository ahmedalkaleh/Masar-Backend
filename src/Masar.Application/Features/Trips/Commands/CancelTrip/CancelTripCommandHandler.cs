using Masar.Application.Common.Interfaces;
using Masar.Domain.Common.Results;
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

        // مسموح فقط إذا كانت Scheduled أو OnTheWay
        if (trip.Status != TripStatus.Scheduled && trip.Status != TripStatus.OnTheWay)
        {
            return Error.Conflict("Trip.InvalidStatusForCancellation", "Trip status does not allow cancellation.");
        }

        trip.Status = TripStatus.Cancelled;
        await _context.SaveChangesAsync(ct);

        _logger.LogInformation("Trip '{TripId}' cancelled successfully.", trip.Id);
        return Result.Updated;
    }
}
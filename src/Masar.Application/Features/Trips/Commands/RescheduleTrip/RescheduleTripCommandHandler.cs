
using Masar.Application.Common.Interfaces;
using Masar.Application.Features.Trips.Commands.RescheduleTrip;
using Masar.Application.Features.Trips.Dtos;
using Masar.Application.Features.Trips.Mappers;
using Masar.Domain.Common.Results;
using Masar.Domain.Trips;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

public class RescheduleTripCommandHandler(
    IAppDbContext context,
    ITripReschedulingService reschedulingService,
    ILogger<RescheduleTripCommandHandler> logger)
    : IRequestHandler<RescheduleTripCommand, Result<TripDto>>
{
    private readonly IAppDbContext _context = context;
    private readonly ITripReschedulingService _reschedulingService = reschedulingService;
    private readonly ILogger<RescheduleTripCommandHandler> _logger = logger;

    public async Task<Result<TripDto>> Handle(
        RescheduleTripCommand command,
        CancellationToken ct)
    {
        // --- 1. Validate command ---

        if (command.TripId == Guid.Empty)
        {
            return Error.Validation(
                "Trip.Id.Required",
                "Trip ID is required.");
        }

        if (command.NewDepartureTime < DateTime.UtcNow)
        {
            _logger.LogWarning(
                "Reschedule trip aborted: New departure time '{NewDepartureTime}' is in the past.",
                command.NewDepartureTime);

            return TripErrors.DepartureTimeInPast;
        }

        // --- 2. Get trip ---

        var trip = await _context.Trips
            .Include(t => t.TripStops.OrderBy(s => s.StopOrder))
            .FirstOrDefaultAsync(
                t => t.Id == command.TripId && !t.IsDelete,
                ct);

        if (trip is null)
        {
            _logger.LogWarning(
                "Reschedule trip aborted: Trip '{TripId}' not found.",
                command.TripId);

            return TripErrors.TripNotFound;
        }

        // --- 3. Validate trip status ---

        if (trip.Status == TripStatus.Completed ||
            trip.Status == TripStatus.Cancelled || 
            trip.Status == TripStatus.OnTheWay)
        {
            _logger.LogWarning(
                "Reschedule trip aborted: Trip '{TripId}' has status '{Status}'.",
                trip.Id,
                trip.Status);

            return Error.Conflict(
                "Trip.InvalidStatusForReschedule",
                "Started or completed or cancelled trips cannot be rescheduled.");
        }

        // --- 4. Reschedule trip ---

        var rescheduleError = await _reschedulingService.RescheduleAsync(
            trip,
            command.NewDepartureTime,
            TrainTripOperation.Reschedule,
            ct);

        if (rescheduleError is not null)
        {
            return rescheduleError;
        }

        // --- 5. Save changes ---

        await _context.SaveChangesAsync(ct);

        _logger.LogInformation(
            "Trip '{TripId}' rescheduled to '{NewDepartureTime}'.",
            trip.Id,
            trip.DepartureTime);

        return trip.ToDto();
    }
}

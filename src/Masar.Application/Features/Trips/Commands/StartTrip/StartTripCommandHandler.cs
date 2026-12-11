using Masar.Application.Common.Interfaces;
using Masar.Domain.Common.Results;
using Masar.Domain.Trips;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Masar.Application.Features.Trips.Commands.OnTheWayTrip
{

    public class StartTripCommandHandler(
    IAppDbContext context,
    ITripReschedulingService reschedulingService,
    ILogger<StartTripCommandHandler> logger)
    : IRequestHandler<StartTripCommand, Result<Updated>>
    {
        private readonly IAppDbContext _context = context;
        private readonly ITripReschedulingService _reschedulingService = reschedulingService;
        private readonly ILogger<StartTripCommandHandler> _logger = logger;

        public async Task<Result<Updated>> Handle(
            StartTripCommand command,
            CancellationToken ct)
        {
            if (command.TripId == Guid.Empty)
            {
                return Error.Validation(
                    "Trip.Id.Required",
                    "Trip ID is required.");
            }

            var trip = await _context.Trips.Include(x => x.Train)
                .FirstOrDefaultAsync(
                    t => t.Id == command.TripId && !t.IsDelete,
                    ct);

            if (trip is null)
            {
                _logger.LogWarning(
                    "Start trip aborted: Trip '{TripId}' not found.",
                    command.TripId);

                return TripErrors.TripNotFound;
            }

            if (trip.Status == TripStatus.OnTheWay)
            {
                _logger.LogWarning(
                    "Start trip aborted: Trip '{TripId}' is already on the way.",
                    command.TripId);

                return Error.Conflict(
                    "Trip.AlreadyOnTheWay",
                    "Trip is already on the way.");
            }

            if (trip.Status == TripStatus.Cancelled)
            {
                _logger.LogWarning(
                    "Start trip aborted: Cancelled trip '{TripId}' cannot be started.",
                    command.TripId);

                return Error.Conflict(
                    "Trip.CancelledCannotBeStarted",
                    "Cancelled trips cannot be started.");
            }

            if (trip.Status == TripStatus.Completed)
            {
                _logger.LogWarning(
                    "Start trip aborted: Completed trip '{TripId}' cannot be started.",
                    command.TripId);

                return Error.Conflict(
                    "Trip.CompletedCannotBeStarted",
                    "Completed trips cannot be started.");
            }

            if (trip.Status != TripStatus.Scheduled)
            {
                _logger.LogWarning(
                    "Start trip aborted: Trip '{TripId}' has invalid status '{Status}'.",
                    command.TripId,
                    trip.Status);

                return Error.Conflict(
                    "Trip.InvalidStatusForStart",
                    "Only scheduled trips can be started.");
            }

            
            if(trip.Train.CurrentStationId != trip.OriginStationId)
            {
                _logger.LogWarning(
                    "Start trip aborted: Train '{TrainId}' is not at the origin station of Trip '{TripId}'.",
                    trip.TrainId,
                    trip.Id);

                return TripErrors.TrainNotAtOriginStation;
            }


            DateTime currentTime = DateTime.UtcNow;

            DateTime departureTime = new(
                trip.DepartureTime.Year,
                trip.DepartureTime.Month,
                trip.DepartureTime.Day,
                trip.DepartureTime.Hour,
                trip.DepartureTime.Minute,
                0);

            DateTime currentTimeWithoutSeconds = new(
                currentTime.Year,
                currentTime.Month,
                currentTime.Day,
                currentTime.Hour,
                currentTime.Minute,
                0);

            if (departureTime > currentTimeWithoutSeconds)
            {
                _logger.LogWarning(
                    "Start trip aborted: Trip '{TripId}' scheduled departure time has not been reached.",
                    command.TripId);

                return Error.Conflict(
                    "Trip.DepartureTimeNotReached",
                    "Trip cannot be started before its scheduled departure time.");
            }

            // --- Reschedule delayed trip ---

            if (departureTime < currentTimeWithoutSeconds)
            {
                var tripWithStops = await _context.Trips
                    .Include(t => t.TripStops.OrderBy(s => s.StopOrder))
                    .FirstAsync(
                    t => t.Id == command.TripId && !t.IsDelete,
                    ct);

                var rescheduleError = await _reschedulingService.RescheduleAsync(
                    tripWithStops,
                    currentTime,
                    TrainTripOperation.Start,
                    ct);

                if (rescheduleError is not null)
                {
                    return rescheduleError;
                }
            }
            // --- Start trip ---

            var tripStartedResult = trip.Start();

            if(tripStartedResult.IsError)
            {
                return tripStartedResult.Errors;
            }

            await _context.SaveChangesAsync(ct);

            _logger.LogInformation(
                "Trip '{TripId}' started successfully and is now OnTheWay.",
                trip.Id);

            return Result.Updated;
        }
    }
}



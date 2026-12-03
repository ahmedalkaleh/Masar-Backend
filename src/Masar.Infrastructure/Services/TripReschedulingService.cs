
using Masar.Application.Common.Interfaces;
using Masar.Domain.Common.Results;
using Masar.Domain.Trains;
using Masar.Domain.Trips;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Masar.Application.Features.Trips.Services;

public class TripReschedulingService(
    IAppDbContext context,
    ITripCollisionChecker collisionChecker,
    ILogger<TripReschedulingService> logger)
    : ITripReschedulingService
{
    private readonly IAppDbContext _context = context;
    private readonly ITripCollisionChecker _collisionChecker = collisionChecker;
    private readonly ILogger<TripReschedulingService> _logger = logger;

    public async Task<Error?> RescheduleAsync(
        Trip trip,
        DateTime newDepartureTime,
        TrainTripOperation operation,
        CancellationToken ct)
    {
        // 1. Get train and validate its speed

        var train = await _context.Trains
            .AsNoTracking()
            .FirstOrDefaultAsync(
                t => t.Id == trip.TrainId && !t.IsDelete,
                ct);

        if (train is null || train.MaxSpeedKmh <= 0)
        {
            _logger.LogWarning(
                "Trip rescheduling failed for trip '{TripId}'. Train '{TrainId}' was not found or has invalid speed.",
                trip.Id,
                trip.TrainId);

            return operation switch
            {
                TrainTripOperation.Reschedule =>
                    Error.Validation(
                        "Train.Invalid",
                        "Train was not found or has an invalid maximum speed."),

                TrainTripOperation.Start =>
                    Error.Validation(
                        "Trip.CannotStart",
                        "The trip cannot start because the train is unavailable or has an invalid maximum speed."),

                _ => throw new ArgumentOutOfRangeException(nameof(operation))
            };
        }

        // 2. Validate previous trip

        var previousTripError = await ValidatePreviousTripAsync(
            trip,
            train,
            newDepartureTime,
            operation,
            ct);

        if (previousTripError is not null)
        {
            return previousTripError;
        }

        // 3. Recalculate stops, arrival time and occupancies

        var calculationResult = await CalculateTripScheduleAsync(
            trip,
            train.MaxSpeedKmh,
            newDepartureTime,
            operation,
            ct);

        if (calculationResult.Error is not null)
        {
            return calculationResult.Error;
        }

        var newEstimatedArrivalTime = calculationResult.EstimatedArrivalTime;
        var updatedStops = calculationResult.UpdatedStops;
        var newTripOccupancies = calculationResult.Occupancies;

        // 4. Validate next trip

        var nextTripError = await ValidateNextTripAsync(
            trip,
            newDepartureTime,
            newEstimatedArrivalTime,
            operation,
            ct);

        if (nextTripError is not null)
        {
            return nextTripError;
        }

        // 5. Check railway segment collisions

        bool hasCollision = await _collisionChecker.HasCollisionAsync(
            newTripOccupancies,
            newDepartureTime,
            newEstimatedArrivalTime,
            ct,
            trip.Id);

        if (hasCollision)
        {
            _logger.LogWarning(
                "Trip rescheduling failed for trip '{TripId}'. Railway segment collision detected.",
                trip.Id);

            return operation switch
            {
                TrainTripOperation.Reschedule =>
                    TripErrors.TemporalCollisionDetected,

                TrainTripOperation.Start =>
                    Error.Conflict(
                        "Trip.CannotStartDueToCollision",
                        "The trip cannot start because its updated schedule conflicts with another trip."),

                _ => throw new ArgumentOutOfRangeException(nameof(operation))
            };
        }

        // 6. Update trip

        var rescheduleResult = trip.Reschedule(
            newDepartureTime,
            newEstimatedArrivalTime,
            updatedStops);

        if (rescheduleResult.IsError)
        {
            _logger.LogWarning(
                "Trip rescheduling failed for trip '{TripId}' due to domain validation.",
                trip.Id);

            // Return the first domain error.
            return rescheduleResult.Errors.FirstOrDefault();
        }

        return null;
    }

    private async Task<Error?> ValidatePreviousTripAsync(
        Trip trip,
        Train train,
        DateTime newDepartureTime,
        TrainTripOperation operation,
        CancellationToken ct)
    {
        var previousTrip = await _context.Trips
            .AsNoTracking()
            .Where(t =>
                t.Id != trip.Id &&
                t.TrainId == trip.TrainId &&
                !t.IsDelete &&
                t.Status != TripStatus.Cancelled &&
                t.DepartureTime < newDepartureTime)
            .OrderByDescending(t => t.DepartureTime)
            .FirstOrDefaultAsync(ct);

        if (previousTrip is not null)
        {
            // Check whether the train is still occupied

            if (newDepartureTime < previousTrip.EstimatedArrivalTime)
            {
                _logger.LogWarning(
                    "Trip validation failed for trip '{TripId}'. Previous trip '{PreviousTripId}' has not arrived yet.",
                    trip.Id,
                    previousTrip.Id);

                return operation switch
                {
                    TrainTripOperation.Reschedule =>
                        Error.Conflict(
                            "Trip.TrainBusy",
                            "New departure time must be after the train's previous trip arrival."),

                    TrainTripOperation.Start =>
                        Error.Conflict(
                            "Trip.TrainBusy",
                            "The train is still occupied by its previous trip and cannot start this trip yet."),

                    _ => throw new ArgumentOutOfRangeException(nameof(operation))
                };
            }

            // Check whether the train is at the correct station

            if (trip.OriginStationId != previousTrip.DestinationStationId)
            {
                _logger.LogWarning(
                    "Trip validation failed for trip '{TripId}'. Its origin station does not match previous trip '{PreviousTripId}' destination.",
                    trip.Id,
                    previousTrip.Id);

                return operation switch
                {
                    TrainTripOperation.Reschedule =>
                        Error.Conflict(
                            "Trip.InvalidOriginStation",
                            "Trip origin station must match the destination station of the train's previous trip."),

                    TrainTripOperation.Start =>
                        Error.Conflict(
                            "Trip.TrainNotAtOrigin",
                            "The train is not at the origin station of this trip."),

                    _ => throw new ArgumentOutOfRangeException(nameof(operation))
                };
            }
        }
        else if (train.CurrentStationId != Guid.Empty &&
                 train.CurrentStationId != trip.OriginStationId)
        {
            _logger.LogWarning(
                "Trip validation failed for trip '{TripId}'. Train '{TrainId}' is not at the trip origin station.",
                trip.Id,
                train.Id);

            return operation switch
            {
                TrainTripOperation.Reschedule =>
                    Error.Conflict(
                        "Trip.InvalidCurrentStation",
                        "Trip origin station must match the station where the train is currently located."),

                TrainTripOperation.Start =>
                    Error.Conflict(
                        "Trip.TrainNotAtOrigin",
                        "The train is not currently at the origin station of this trip."),

                _ => throw new ArgumentOutOfRangeException(nameof(operation))
            };
        }

        return null;
    }

    private async Task<ScheduleCalculationResult> CalculateTripScheduleAsync(
        Trip trip,
        double maxSpeedKmh,
        DateTime newDepartureTime,
        TrainTripOperation operation,
        CancellationToken ct)
    {
        var sortedStops = trip.TripStops
            .OrderBy(s => s.StopOrder)
            .ToList();

        var stationIds = sortedStops
            .Select(s => s.StationId)
            .ToList();

        stationIds.Add(trip.OriginStationId);
        stationIds.Add(trip.DestinationStationId);

        var routeSegments = await _context.RouteSegments
            .AsNoTracking()
            .Where(s =>
                stationIds.Contains(s.FirstStationId) &&
                stationIds.Contains(s.SecondStationId))
            .ToListAsync(ct);

        DateTime currentDeparture = newDepartureTime;

        var updatedStops =
            new List<(Guid StopId, DateTime ScheduledArrival, int DwellTimeMinutes)>();

        var occupancies = new List<SegmentOccupancy>();

        for (int i = 0; i < sortedStops.Count; i++)
        {
            Guid previousStationId = i == 0
                ? trip.OriginStationId
                : sortedStops[i - 1].StationId;

            var currentStop = sortedStops[i];

            var segment = routeSegments.FirstOrDefault(s =>
                (s.FirstStationId == previousStationId &&
                 s.SecondStationId == currentStop.StationId) ||
                (s.FirstStationId == currentStop.StationId &&
                 s.SecondStationId == previousStationId));

            if (segment is null)
            {
                _logger.LogWarning(
                    "Trip schedule calculation failed. Segment between '{PreviousStationId}' and '{CurrentStationId}' was not found.",
                    previousStationId,
                    currentStop.StationId);

                return ScheduleCalculationResult.Failed(
                    GetSegmentNotFoundError(operation));
            }

            double pureTimeMinutes =
                ((double)segment.DistanceKm / maxSpeedKmh) * 60;

            double paddedTimeMinutes = pureTimeMinutes * 1.05;

            DateTime arrivalTime =
                currentDeparture.AddMinutes(paddedTimeMinutes);

            int dwellMinutes = currentStop.DwellTimeMinutes > 0
                ? currentStop.DwellTimeMinutes
                : 5;

            updatedStops.Add((
                currentStop.Id,
                arrivalTime,
                dwellMinutes));

            occupancies.Add(new SegmentOccupancy(
                previousStationId,
                currentStop.StationId,
                currentDeparture,
                arrivalTime));

            currentDeparture = arrivalTime.AddMinutes(dwellMinutes);
        }

        // Calculate final segment

        Guid lastStationId = sortedStops.Count > 0
            ? sortedStops.Last().StationId
            : trip.OriginStationId;

        var finalSegment = routeSegments.FirstOrDefault(s =>
            (s.FirstStationId == lastStationId &&
             s.SecondStationId == trip.DestinationStationId) ||
            (s.FirstStationId == trip.DestinationStationId &&
             s.SecondStationId == lastStationId));

        if (finalSegment is null)
        {
            _logger.LogWarning(
                "Trip schedule calculation failed. Final segment to destination station '{DestinationStationId}' was not found.",
                trip.DestinationStationId);

            return ScheduleCalculationResult.Failed(
                GetSegmentNotFoundError(operation));
        }

        double finalPureTimeMinutes =
            ((double)finalSegment.DistanceKm / maxSpeedKmh) * 60;

        double finalPaddedTimeMinutes =
            finalPureTimeMinutes * 1.05;

        DateTime estimatedArrivalTime =
            currentDeparture.AddMinutes(finalPaddedTimeMinutes);

        occupancies.Add(new SegmentOccupancy(
            lastStationId,
            trip.DestinationStationId,
            currentDeparture,
            estimatedArrivalTime));

        return ScheduleCalculationResult.Success(
            estimatedArrivalTime,
            updatedStops,
            occupancies);
    }

    private async Task<Error?> ValidateNextTripAsync(
    Trip trip,
    DateTime newDepartureTime,
    DateTime newEstimatedArrivalTime,
    TrainTripOperation operation,
    CancellationToken ct)
    {
        var nextTrip = await _context.Trips
            .AsNoTracking()
            .Where(t =>
                t.Id != trip.Id &&
                t.TrainId == trip.TrainId &&
                !t.IsDelete &&
                t.Status != TripStatus.Cancelled &&
                t.DepartureTime > newDepartureTime)
            .OrderBy(t => t.DepartureTime)
            .FirstOrDefaultAsync(ct);

        if (nextTrip is null)
        {
            return null;
        }

        // Check whether the current trip finishes before the next trip

        if (newEstimatedArrivalTime > nextTrip.DepartureTime)
        {
            _logger.LogWarning(
                "Trip validation failed for trip '{TripId}'. New arrival time conflicts with next trip '{NextTripId}'.",
                trip.Id,
                nextTrip.Id);

            return operation switch
            {
                TrainTripOperation.Reschedule =>
                    Error.Conflict(
                        "Trip.TrainBusy",
                        "New estimated arrival time conflicts with the train's next scheduled trip."),

                TrainTripOperation.Start =>
                    Error.Conflict(
                        "Trip.CannotStart",
                        "The trip cannot start because its updated arrival time conflicts with the train's next scheduled trip."),

                _ => throw new ArgumentOutOfRangeException(nameof(operation))
            };
        }

        // Check whether the destination matches the next trip origin

        if (trip.DestinationStationId != nextTrip.OriginStationId)
        {
            _logger.LogWarning(
                "Trip validation failed for trip '{TripId}'. Its destination station does not match next trip '{NextTripId}' origin.",
                trip.Id,
                nextTrip.Id);

            return operation switch
            {
                TrainTripOperation.Reschedule =>
                    Error.Conflict(
                        "Trip.InvalidDestinationStation",
                        "Trip destination station must match the origin station of the train's next trip."),

                TrainTripOperation.Start =>
                    Error.Conflict(
                        "Trip.TrainNotAtNextOrigin",
                        "The trip cannot start because its destination does not match the origin of the train's next trip."),

                _ => throw new ArgumentOutOfRangeException(nameof(operation))
            };
        }

        return null;
    }

    private static Error GetSegmentNotFoundError(
        TrainTripOperation operation)
    {
        return operation switch
        {
            TrainTripOperation.Reschedule =>
                TripErrors.SegmentNotFound,

            TrainTripOperation.Start =>
                Error.Conflict(
                    "Trip.CannotStart",
                    "The trip cannot start because a required route segment was not found."),

            _ => throw new ArgumentOutOfRangeException(nameof(operation))
        };
    }

    private sealed record ScheduleCalculationResult(
        Error? Error,
        DateTime EstimatedArrivalTime,
        List<(Guid StopId, DateTime ScheduledArrival, int DwellTimeMinutes)> UpdatedStops,
        List<SegmentOccupancy> Occupancies)
    {
        public static ScheduleCalculationResult Failed(Error error)
            => new(error, default, [], []);

        public static ScheduleCalculationResult Success(
            DateTime estimatedArrivalTime,
            List<(Guid StopId, DateTime ScheduledArrival, int DwellTimeMinutes)> updatedStops,
            List<SegmentOccupancy> occupancies)
            => new(null, estimatedArrivalTime, updatedStops, occupancies);
    }
}

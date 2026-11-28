using Masar.Application.Common.Interfaces;
using Masar.Application.Features.Trips.Dtos;
using Masar.Application.Features.Trips.Mappers;
using Masar.Domain.Common.Results;
using Masar.Domain.Trips;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Masar.Application.Features.Trips.Commands.RescheduleTrip;

public class RescheduleTripCommandHandler(
    IAppDbContext context,
    ITripCollisionChecker collisionChecker,
    ILogger<RescheduleTripCommandHandler> logger)
    : IRequestHandler<RescheduleTripCommand, Result<TripDto>>
{
    private readonly IAppDbContext _context = context;
    private readonly ITripCollisionChecker _collisionChecker = collisionChecker;
    private readonly ILogger<RescheduleTripCommandHandler> _logger = logger;

    public async Task<Result<TripDto>> Handle(RescheduleTripCommand command, CancellationToken ct)
    {
        if (command.TripId == Guid.Empty)
        {
            return Error.Validation("Trip.Id.Required", "Trip ID is required.");
        }

        if (command.NewDepartureTime < DateTime.UtcNow)
        {
            _logger.LogWarning("Reschedule trip aborted: New departure time '{NewDepartureTime}' is in the past.", command.NewDepartureTime);
            return TripErrors.DepartureTimeInPast;
        }

        var trip = await _context.Trips
            .Include(t => t.TripStops.OrderBy(s => s.StopOrder))
            .FirstOrDefaultAsync(t => t.Id == command.TripId && !t.IsDelete, ct);

        if (trip is null)
        {
            _logger.LogWarning("Reschedule trip aborted: Trip '{TripId}' not found.", command.TripId);
            return TripErrors.TripNotFound;
        }

        if (trip.Status == TripStatus.Completed || trip.Status == TripStatus.Cancelled)
        {
            _logger.LogWarning("Reschedule trip aborted: Trip '{TripId}' has status '{Status}'.", command.TripId, trip.Status);
            return Error.Conflict("Trip.InvalidStatusForReschedule", "Completed or cancelled trips cannot be rescheduled.");
        }

        var train = await _context.Trains
            .AsNoTracking()
            .FirstOrDefaultAsync(t => t.Id == trip.TrainId && !t.IsDelete, ct);

        if (train is null || train.MaxSpeedKmh <= 0)
        {
            _logger.LogWarning("Reschedule trip aborted: Train '{TrainId}' not found or has invalid speed.", trip.TrainId);
            return Error.Validation("Train.Invalid", "Train was not found or has an invalid maximum speed.");
        }

        // --- 1. التحقق من تسلسل رحلات القطار وموقع انطلاقه (باستثناء الرحلة الحالية) ---
        var lastTrainTrip = await _context.Trips
            .AsNoTracking()
            .Where(t =>
                t.Id != trip.Id &&
                t.TrainId == trip.TrainId &&
                !t.IsDelete &&
                t.Status != TripStatus.Cancelled)
            .OrderByDescending(t => t.EstimatedArrivalTime)
            .ThenByDescending(t => t.DepartureTime)
            .FirstOrDefaultAsync(ct);

        if (lastTrainTrip is not null)
        {
            if (command.NewDepartureTime < lastTrainTrip.EstimatedArrivalTime)
            {
                _logger.LogWarning(
                    "Reschedule trip aborted: New departure '{NewDepartureTime}' is earlier than previous trip arrival '{LastArrivalTime}'.",
                    command.NewDepartureTime,
                    lastTrainTrip.EstimatedArrivalTime);

                return Error.Conflict(
                    "Trip.TrainBusy",
                    "New departure time must be after the train's previous scheduled trip ends.");
            }

            if (trip.OriginStationId != lastTrainTrip.DestinationStationId)
            {
                return Error.Conflict(
                    "Trip.InvalidOriginStation",
                    "Trip origin station must match the destination station of the train's last scheduled trip.");
            }
        }
        else if (train.CurrentStationId != Guid.Empty && train.CurrentStationId != trip.OriginStationId)
        {
            return Error.Conflict(
                "Trip.InvalidCurrentStation",
                "Trip origin station must match the station where the train is currently located.");
        }

        // --- 2. إعادة حساب التوقفات والوصول التقديري والقطاعات ---
        var sortedStops = trip.TripStops.OrderBy(s => s.StopOrder).ToList();

        var stationIds = sortedStops.Select(s => s.StationId).ToList();
        stationIds.Add(trip.OriginStationId);
        stationIds.Add(trip.DestinationStationId);

        var routeSegments = await _context.RouteSegments
            .AsNoTracking()
            .Where(s => stationIds.Contains(s.FirstStationId) && stationIds.Contains(s.SecondStationId))
            .ToListAsync(ct);

        DateTime currentDeparture = command.NewDepartureTime;
        var updatedStops = new List<(Guid StopId, DateTime ScheduledArrival, int DwellTimeMinutes)>();
        var newTripOccupancies = new List<SegmentOccupancy>();

        for (int i = 0; i < sortedStops.Count; i++)
        {
            Guid prevStationId = i == 0 ? trip.OriginStationId : sortedStops[i - 1].StationId;
            var currentStop = sortedStops[i];

            var segment = routeSegments.FirstOrDefault(s =>
                (s.FirstStationId == prevStationId && s.SecondStationId == currentStop.StationId) ||
                (s.FirstStationId == currentStop.StationId && s.SecondStationId == prevStationId));

            if (segment is null)
            {
                _logger.LogWarning("Reschedule trip aborted: Segment between '{PrevStationId}' and '{CurrentStationId}' not found.", prevStationId, currentStop.StationId);
                return TripErrors.SegmentNotFound;
            }

            double pureTimeMinutes = ((double)segment.DistanceKm / train.MaxSpeedKmh) * 60;
            double paddedTimeMinutes = pureTimeMinutes * 1.05;

            DateTime arrivalTime = currentDeparture.AddMinutes(paddedTimeMinutes);
            int dwellMinutes = currentStop.DwellTimeMinutes > 0 ? currentStop.DwellTimeMinutes : 5;

            updatedStops.Add((currentStop.Id, arrivalTime, dwellMinutes));
            newTripOccupancies.Add(new SegmentOccupancy(
                prevStationId,
                currentStop.StationId,
                currentDeparture,
                arrivalTime
            ));

            currentDeparture = arrivalTime.AddMinutes(dwellMinutes);
        }

        Guid lastStationId = sortedStops.Count > 0
            ? sortedStops.Last().StationId
            : trip.OriginStationId;

        var finalSegment = routeSegments.FirstOrDefault(s =>
            (s.FirstStationId == lastStationId && s.SecondStationId == trip.DestinationStationId) ||
            (s.FirstStationId == trip.DestinationStationId && s.SecondStationId == lastStationId));

        if (finalSegment is null)
        {
            _logger.LogWarning("Reschedule trip aborted: Final segment to station '{DestinationStationId}' not found.", trip.DestinationStationId);
            return TripErrors.SegmentNotFound;
        }

        double finalPureTimeMinutes = ((double)finalSegment.DistanceKm / train.MaxSpeedKmh) * 60;
        double finalPaddedTimeMinutes = finalPureTimeMinutes * 1.05;
        DateTime newEstimatedArrivalTime = currentDeparture.AddMinutes(finalPaddedTimeMinutes);

        newTripOccupancies.Add(new SegmentOccupancy(
            lastStationId,
            trip.DestinationStationId,
            currentDeparture,
            newEstimatedArrivalTime
        ));

        // --- 3. فحص التعارض على السكك ---
        // ملاحظة: يُفضّل تمرير trip.Id لاستثنائه داخل TripCollisionChecker حتى لا يتصادم مع جدوله القديم
        bool hasCollision = await _collisionChecker.HasCollisionAsync(
            newTripOccupancies,
            command.NewDepartureTime,
            newEstimatedArrivalTime,
            ct,
            trip.Id);

        if (hasCollision)
        {
            _logger.LogWarning("Reschedule trip aborted: Collision detected for trip '{TripId}'.", trip.Id);
            return TripErrors.TemporalCollisionDetected;
        }

        var rescheduleResult = trip.Reschedule(
            command.NewDepartureTime,
            newEstimatedArrivalTime,
            updatedStops);

        if (rescheduleResult.IsError)
            return rescheduleResult.Errors;

        await _context.SaveChangesAsync(ct);

        _logger.LogInformation("Trip '{TripId}' rescheduled to '{NewDepartureTime}'.", trip.Id, trip.DepartureTime);
        return trip.ToDto();
    }
}
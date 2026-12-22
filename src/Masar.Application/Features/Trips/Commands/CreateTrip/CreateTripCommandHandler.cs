using Masar.Application.Common.Interfaces;
using Masar.Application.Features.Trips.Dtos;
using Masar.Application.Features.Trips.Mappers;
using Masar.Domain.Common.Results;
using Masar.Domain.Trains;
using Masar.Domain.Trips;
using Masar.Domain.TripStops;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Masar.Application.Features.Trips.Commands.CreateTrip;

public class CreateTripCommandHandler(
    ILogger<CreateTripCommandHandler> logger,
    IAppDbContext context,
    ITripCollisionChecker collisionChecker)
    : IRequestHandler<CreateTripCommand, Result<TripDto>>
{
    private readonly ILogger<CreateTripCommandHandler> _logger = logger;
    private readonly IAppDbContext _context = context;
    private readonly ITripCollisionChecker _collisionChecker = collisionChecker;

    public async Task<Result<TripDto>> Handle(
        CreateTripCommand command,
        CancellationToken ct)
    {
        var existingTrain = await _context.Trains
            .AsNoTracking()
            .FirstOrDefaultAsync(t => t.Id == command.TrainId && !t.IsDelete, ct);

        if (existingTrain == null)
        {
            _logger.LogWarning(
                "Trip creation aborted: Train with ID '{TrainId}' not found.",
                command.TrainId);

            return TrainErrors.TrainNotFound;
        }

        if (existingTrain.MaxSpeedKmh <= 0)
        {
            _logger.LogWarning(
                "Trip creation aborted: Train '{TrainId}' has invalid MaxSpeedKmh '{Speed}'.",
                command.TrainId,
                existingTrain.MaxSpeedKmh);

            return Error.Validation(
                "Train.InvalidSpeed",
                "Train maximum speed must be greater than zero.");
        }

        var routeTemplate = await _context.RouteTemplates
            .Include(rt => rt.RouteTemplateStops.OrderBy(s => s.StopOrder))
                .ThenInclude(s => s.Station)
            .FirstOrDefaultAsync(rt => rt.Id == command.RoutTemplateId, ct);

        if (routeTemplate == null)
        {
            _logger.LogWarning(
                "Trip creation aborted: Route template with ID '{RouteTemplateId}' not found.",
                command.RoutTemplateId);

            return TripErrors.RouteTemplateNotFound;
        }

        // --- التحقق من تسلسل رحلات القطار وموقع انطلاقه ---

        var lastTrainTrip = await _context.Trips
            .AsNoTracking()
            .Where(t =>
                t.TrainId == command.TrainId &&
                !t.IsDelete &&
                t.Status != TripStatus.Cancelled)
            .OrderByDescending(t => t.EstimatedArrivalTime)
            .ThenByDescending(t => t.DepartureTime)
            .FirstOrDefaultAsync(ct);

        if (lastTrainTrip != null)
        {
            if (command.DepartureTime < lastTrainTrip.EstimatedArrivalTime)
            {
                _logger.LogWarning(
                    "Trip creation aborted: Train '{TrainId}' departure '{DepartureTime}' is earlier than last trip arrival '{LastArrivalTime}'.",
                    command.TrainId,
                    command.DepartureTime,
                    lastTrainTrip.EstimatedArrivalTime);

                return Error.Conflict(
                    "Trip.TrainBusy",
                    "New trip departure time must be after the train's previous scheduled trip ends.");
            }

            if (routeTemplate.StartStationId != lastTrainTrip.DestinationStationId)
            {
                _logger.LogWarning(
                    "Trip creation aborted: Train '{TrainId}' starts at '{StartStationId}' but last trip ended at '{LastDestinationStationId}'.",
                    command.TrainId,
                    routeTemplate.StartStationId,
                    lastTrainTrip.DestinationStationId);

                return Error.Conflict(
                    "Trip.InvalidOriginStation",
                    "New trip origin station must match the destination station of the train's last scheduled trip.");
            }
        }
        else if (existingTrain.CurrentStationId != Guid.Empty &&
                 existingTrain.CurrentStationId != routeTemplate.StartStationId)
        {
            _logger.LogWarning(
                "Trip creation aborted: Train '{TrainId}' current station is '{CurrentStationId}', but requested start station is '{StartStationId}'.",
                command.TrainId,
                existingTrain.CurrentStationId,
                routeTemplate.StartStationId);

            return Error.Conflict(
                "Trip.InvalidCurrentStation",
                "New trip origin station must match the station where the train is currently located.");
        }

        // --- ترتيب المحطات الوسيطة والتحقق من أوقات التوقف ---

        var sortedTemplateStops = routeTemplate.RouteTemplateStops
            .OrderBy(s => s.StopOrder)
            .ToList();

        if (command.DwellTimes is null ||
            command.DwellTimes.Count != sortedTemplateStops.Count)
        {
            _logger.LogWarning(
                "Trip creation aborted: Dwell times count does not match route template stops count. Expected '{ExpectedCount}', received '{ReceivedCount}'.",
                sortedTemplateStops.Count,
                command.DwellTimes?.Count ?? 0);

            return Error.Validation(
                "Trip.InvalidDwellTimesCount",
                "The number of dwell times must match the number of intermediate stops in the route template.");
        }

        if (command.DwellTimes.Any(dwellTime => dwellTime < 0))
        {
            _logger.LogWarning(
                "Trip creation aborted: One or more dwell times have negative values.");

            return Error.Validation(
                "Trip.InvalidDwellTime",
                "Dwell time cannot be negative.");
        }

        var allStationIds = sortedTemplateStops
            .Select(s => s.StationId)
            .ToList();

        allStationIds.Add(routeTemplate.StartStationId);
        allStationIds.Add(routeTemplate.EndStationId);

        var routeSegments = await _context.RouteSegments
            .AsNoTracking()
            .Where(s =>
                allStationIds.Contains(s.FirstStationId) &&
                allStationIds.Contains(s.SecondStationId))
            .ToListAsync(ct);

        // --- 1. حساب التوقفات الوسطى والقطاع الأخير ---

        DateTime currentDeparture = command.DepartureTime;

        var calculatedStops = new List<TripStop>();
        var newTripOccupancies = new List<SegmentOccupancy>();

        for (int i = 0; i < sortedTemplateStops.Count; i++)
        {
            Guid prevStationId = i == 0
                ? routeTemplate.StartStationId
                : sortedTemplateStops[i - 1].StationId;

            var currentTemplateStop = sortedTemplateStops[i];

            var segment = routeSegments.FirstOrDefault(s =>
                (s.FirstStationId == prevStationId &&
                 s.SecondStationId == currentTemplateStop.StationId) ||
                (s.FirstStationId == currentTemplateStop.StationId &&
                 s.SecondStationId == prevStationId));

            if (segment == null)
            {
                _logger.LogWarning(
                    "Trip creation aborted: Route segment between stations '{PrevStationId}' and '{CurrentStationId}' not found.",
                    prevStationId,
                    currentTemplateStop.StationId);

                return TripErrors.SegmentNotFound;
            }

            double pureTimeMinutes =
                ((double)segment.DistanceKm / existingTrain.MaxSpeedKmh) * 60;

            double paddedTimeMinutes = pureTimeMinutes * 1.05;

            DateTime arrivalTime = currentDeparture.AddMinutes(paddedTimeMinutes);

            // أخذ وقت التوقف الخاص بالمحطة الحالية حسب ترتيبها.
            int dwellMinutes = command.DwellTimes[i];

            var tripStopResult = TripStop.Create(
                id: Guid.NewGuid(),
                stationId: currentTemplateStop.StationId,
                stopOrder: currentTemplateStop.StopOrder,
                scheduledArrival: arrivalTime,
                dwellTimeMinutes: dwellMinutes
            );

            if (tripStopResult.IsError)
                return tripStopResult.Errors;

            calculatedStops.Add(tripStopResult.Value);

            newTripOccupancies.Add(new SegmentOccupancy(
                prevStationId,
                currentTemplateStop.StationId,
                currentDeparture,
                arrivalTime
            ));

            currentDeparture = arrivalTime.AddMinutes(dwellMinutes);
        }

        Guid lastStationId = sortedTemplateStops.Count > 0
            ? sortedTemplateStops.Last().StationId
            : routeTemplate.StartStationId;

        var finalSegment = routeSegments.FirstOrDefault(s =>
            (s.FirstStationId == lastStationId &&
             s.SecondStationId == routeTemplate.EndStationId) ||
            (s.FirstStationId == routeTemplate.EndStationId &&
             s.SecondStationId == lastStationId));

        if (finalSegment == null)
        {
            _logger.LogWarning(
                "Trip creation aborted: Final route segment to station '{EndStationId}' not found.",
                routeTemplate.EndStationId);

            return TripErrors.SegmentNotFound;
        }

        double finalPureTimeMinutes =
            ((double)finalSegment.DistanceKm / existingTrain.MaxSpeedKmh) * 60;

        double finalPaddedTimeMinutes = finalPureTimeMinutes * 1.05;

        DateTime lastArrivalTime = currentDeparture.AddMinutes(finalPaddedTimeMinutes);

        newTripOccupancies.Add(new SegmentOccupancy(
            lastStationId,
            routeTemplate.EndStationId,
            currentDeparture,
            lastArrivalTime
        ));

        // --- 2. فحص التعارض على السكك ---

        bool hasCollision = await _collisionChecker.HasCollisionAsync(
            newTripOccupancies,
            command.DepartureTime,
            lastArrivalTime,
            ct);

        if (hasCollision)
        {
            _logger.LogWarning(
                "Trip creation aborted: Collision detected on single-track route.");

            return TripErrors.TemporalCollisionDetected;
        }

        // --- 3. إنشاء الرحلة وحفظها ---

        var createTripResult = Trip.Create(
            id: Guid.NewGuid(),
            trainId: command.TrainId,
            originStationId: routeTemplate.StartStationId,
            destinationStationId: routeTemplate.EndStationId,
            departureTime: command.DepartureTime,
            estimatedArrivalTime: lastArrivalTime,
            tripStops: calculatedStops
        );

        if (createTripResult.IsError)
            return createTripResult.Errors;

        var trip = createTripResult.Value;

        _context.Trips.Add(trip);

        await _context.SaveChangesAsync(ct);

        _logger.LogInformation(
            "Trip created successfully with ID '{TripId}' for Train ID '{TrainId}'.",
            trip.Id,
            trip.TrainId);

        return trip.ToDto();
    }
}
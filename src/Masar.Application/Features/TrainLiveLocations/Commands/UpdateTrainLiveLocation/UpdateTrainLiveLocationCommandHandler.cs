using Masar.Application.Common.Interfaces;
using Masar.Application.Features.Trips.Common;
using Masar.Domain.Common.Results;
using Masar.Domain.TrainLiveLocations;
using Masar.Domain.Trips;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Masar.Application.Features.TrainLiveLocations.Commands.UpdateTrainLiveLocation;

public sealed class UpdateTrainLiveLocationCommandHandler(
    IAppDbContext context,
    ITrainLiveLocationNotifier notifier,
    IUser currentUserService,
    ILogger<UpdateTrainLiveLocationCommandHandler> logger)
    : IRequestHandler<UpdateTrainLiveLocationCommand, Result<Updated>>
{
    private readonly IAppDbContext _context = context;
    private readonly ITrainLiveLocationNotifier _notifier = notifier;
    private readonly IUser _currentUserService = currentUserService;
    private readonly ILogger<UpdateTrainLiveLocationCommandHandler> _logger = logger;

    public async Task<Result<Updated>> Handle(
        UpdateTrainLiveLocationCommand request,
        CancellationToken cancellationToken)
    {
        // 1. Find trip.
        var trip = await _context.Trips
            .Include(x => x.TripStops)
            .FirstOrDefaultAsync(
                x => x.Id == request.TripId,
                cancellationToken);

        if (trip is null)
            return TrainLiveLocationErrors.TripNotFound;

        // 2. Reject completed or cancelled trips.
        if (trip.Status == TripStatus.Completed ||
            trip.Status == TripStatus.Cancelled)
        {
            return TrainLiveLocationErrors.TripNotActive;
        }

        // 3. Verify that current user is Admin or assigned Staff for this trip.
        var staffCheck = await TripStaffAssignmentChecker.EnsureAssignedAsync(
            _context,
            trip.Id,
            _currentUserService.Id,
            _currentUserService.IsAdmin,
            cancellationToken);

        if (staffCheck.IsError)
        {
            _logger.LogWarning(
                "Live location update forbidden: User {UserId} is not assigned to Trip {TripId}.",
                _currentUserService.Id,
                trip.Id);

            return staffCheck.Errors;
        }

        // 4. Validate optional route segment.
        if (request.CurrentSegmentId.HasValue)
        {
            var segment = await _context.RouteSegments
                .FirstOrDefaultAsync(
                    x => x.Id == request.CurrentSegmentId.Value,
                    cancellationToken);

            if (segment is null)
                return TrainLiveLocationErrors.SegmentNotFound;

            var orderedStationIds = new List<Guid>
            {
                trip.OriginStationId
            };

            orderedStationIds.AddRange(
                trip.TripStops
                    .Where(x => !x.IsDelete)
                    .OrderBy(x => x.StopOrder)
                    .Select(x => x.StationId));

            orderedStationIds.Add(trip.DestinationStationId);

            var segmentBelongsToTrip = false;

            for (var i = 0; i < orderedStationIds.Count - 1; i++)
            {
                var firstStationId = orderedStationIds[i];
                var secondStationId = orderedStationIds[i + 1];

                if (
                    (segment.FirstStationId == firstStationId &&
                     segment.SecondStationId == secondStationId) ||
                    (segment.FirstStationId == secondStationId &&
                     segment.SecondStationId == firstStationId))
                {
                    segmentBelongsToTrip = true;
                    break;
                }
            }

            if (!segmentBelongsToTrip)
                return TrainLiveLocationErrors.SegmentNotInTrip;
        }

        // 4.5. Calculate trip progress percentage automatically.
        var stations = await _context.Stations
            .AsNoTracking()
            .Where(s => s.Id == trip.OriginStationId || s.Id == trip.DestinationStationId)
            .ToListAsync(cancellationToken);

        var originStation = stations.FirstOrDefault(s => s.Id == trip.OriginStationId);
        var destinationStation = stations.FirstOrDefault(s => s.Id == trip.DestinationStationId);

        double progressPercentage = 0;

        if (originStation is not null && destinationStation is not null)
        {
            var totalDistanceKm = CalculateHaversineDistanceKm(
                (double)originStation.Latitude,
                (double)originStation.Longitude,
                (double)destinationStation.Latitude,
                (double)destinationStation.Longitude);

            var remainingDistanceKm = CalculateHaversineDistanceKm(
                (double)request.Latitude,
                (double)request.Longitude,
                (double)destinationStation.Latitude,
                (double)destinationStation.Longitude);

            if (totalDistanceKm > 0)
            {
                progressPercentage = Math.Round(
                    Math.Clamp(((totalDistanceKm - remainingDistanceKm) / totalDistanceKm) * 100.0, 0, 100),
                    2);
            }
        }

        // 5. Create new location record.
        var lastUpdatedUtc = DateTime.UtcNow;

        var locationResult = TrainLiveLocation.Create(
            Guid.NewGuid(),
            trip.Id,
            request.CurrentSegmentId,
            progressPercentage,
            request.Latitude,
            request.Longitude,
            request.SpeedKmh,
            request.DelayMinutes,
            lastUpdatedUtc);

        if (locationResult.IsError)
            return locationResult.Errors;

        // 6. Update trip status on first location update.
        if (trip.Status == TripStatus.Scheduled)
        {
            trip.Status = TripStatus.OnTheWay;
        }

        // 7. Add new location record.
        await _context.TrainLiveLocations.AddAsync(
            locationResult.Value,
            cancellationToken);

        // 8. Save everything before broadcasting.
        await _context.SaveChangesAsync(cancellationToken);

        // 9. Create broadcast message.
        var message = new LiveLocationUpdateMessage(
            trip.Id,
            request.CurrentSegmentId,
            locationResult.Value.ProgressPercentage,
            request.Latitude,
            request.Longitude,
            request.SpeedKmh,
            request.DelayMinutes,
            lastUpdatedUtc);

        // 10. Broadcast to clients watching this trip.
        try
        {
            await _notifier.NotifyLocationUpdatedAsync(
                message,
                cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "Failed to broadcast live location for Trip {TripId}",
                trip.Id);
        }

        // 11. Log successful operation.
        _logger.LogInformation(
            "Live location updated for Trip {TripId}. Progress: {Progress}%, Latitude: {Latitude}, Longitude: {Longitude}",
            trip.Id,
            locationResult.Value.ProgressPercentage,
            request.Latitude,
            request.Longitude);

        return Result.Updated;
    }

    private static double CalculateHaversineDistanceKm(
        double lat1,
        double lon1,
        double lat2,
        double lon2)
    {
        const double earthRadiusKm = 6371.0;

        var dLat = (lat2 - lat1) * Math.PI / 180.0;
        var dLon = (lon2 - lon1) * Math.PI / 180.0;

        var a = Math.Sin(dLat / 2) * Math.Sin(dLat / 2) +
                Math.Cos(lat1 * Math.PI / 180.0) * Math.Cos(lat2 * Math.PI / 180.0) *
                Math.Sin(dLon / 2) * Math.Sin(dLon / 2);

        var c = 2 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1 - a));
        return earthRadiusKm * c;
    }
}
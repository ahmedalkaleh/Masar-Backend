namespace Masar.Application.Features.TrainLiveLocations;

public sealed record LiveLocationUpdateMessage(
    Guid TripId,
    Guid? CurrentSegmentId,
    double ProgressPercentage,
    decimal Latitude,
    decimal Longitude,
    decimal SpeedKmh,
    int DelayMinutes,
    DateTime LastUpdatedUtc
);
namespace Masar.Application.Features.TrainLiveLocations;

public sealed record LiveLocationUpdateMessage(
    Guid TripId,
    Guid? CurrentSegmentId,
    decimal Latitude,
    decimal Longitude,
    decimal SpeedKmh,
    int DelayMinutes,
    DateTime LastUpdatedUtc
);
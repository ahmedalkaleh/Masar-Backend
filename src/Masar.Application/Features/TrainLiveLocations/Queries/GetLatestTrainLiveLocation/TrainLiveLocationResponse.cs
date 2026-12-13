namespace Masar.Application.Features.TrainLiveLocations.Queries
    .GetLatestTrainLiveLocation;

public sealed record TrainLiveLocationResponse(
    Guid TripId,
    Guid? CurrentSegmentId,
    double ProgressPercentage,
    decimal Latitude,
    decimal Longitude,
    decimal SpeedKmh,
    int DelayMinutes,
    DateTime LastUpdatedUtc
);
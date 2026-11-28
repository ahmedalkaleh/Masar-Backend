namespace Masar.Application.Features.TrainLiveLocations.Queries
    .GetLatestTrainLiveLocation;

public sealed record TrainLiveLocationResponse(
    Guid TripId,
    Guid? CurrentSegmentId,
    decimal Latitude,
    decimal Longitude,
    decimal SpeedKmh,
    int DelayMinutes,
    DateTime LastUpdatedUtc
);
namespace Masar.Application.Features.TrainLiveLocations.Queries
    .GetTrainLiveLocationHistory;

public sealed record TrainLiveLocationHistoryResponse(
    IReadOnlyList<TrainLiveLocationHistoryItem> Items,
    int PageNumber,
    int PageSize,
    int TotalCount,
    int TotalPages,
    bool HasPreviousPage,
    bool HasNextPage
);

public sealed record TrainLiveLocationHistoryItem(
    Guid Id,
    Guid TripId,
    Guid? CurrentSegmentId,
    double ProgressPercentage,
    decimal Latitude,
    decimal Longitude,
    decimal SpeedKmh,
    int DelayMinutes,
    DateTime LastUpdatedUtc
);
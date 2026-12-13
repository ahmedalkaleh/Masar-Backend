using Masar.Domain.Common;
using Masar.Domain.Common.Results;
using Masar.Domain.RouteSegments;
using Masar.Domain.Trips;

namespace Masar.Domain.TrainLiveLocations;

public class TrainLiveLocation : AuditableEntity
{
    public Guid TripId { get; private set; }

    public Guid? CurrentSegmentId { get; private set; }

    public double ProgressPercentage { get; private set; }

    public decimal CurrentLatitude { get; private set; }

    public decimal CurrentLongitude { get; private set; }

    public decimal CurrentSpeedKmh { get; private set; }

    public int DelayMinutes { get; private set; }

    public DateTime LastUpdatedUtcdatetime2 { get; private set; }

    public bool IsDelete { get; private set; }

    public virtual RouteSegment? CurrentSegment { get; private set; }

    public virtual Trip Trip { get; private set; } = null!;

    private TrainLiveLocation() { }

    private TrainLiveLocation(
        Guid id,
        Guid tripId,
        Guid? currentSegmentId,
        double progressPercentage,
        decimal latitude,
        decimal longitude,
        decimal speedKmh,
        int delayMinutes,
        DateTime lastUpdatedUtc)
        : base(id)
    {
        TripId = tripId;
        CurrentSegmentId = currentSegmentId;
        ProgressPercentage = Math.Round(Math.Clamp(progressPercentage, 0, 100), 2);
        CurrentLatitude = latitude;
        CurrentLongitude = longitude;
        CurrentSpeedKmh = speedKmh;
        DelayMinutes = delayMinutes;
        LastUpdatedUtcdatetime2 = lastUpdatedUtc;
        IsDelete = false;
    }

    public static Result<TrainLiveLocation> Create(
        Guid id,
        Guid tripId,
        Guid? currentSegmentId,
        double progressPercentage,
        decimal latitude,
        decimal longitude,
        decimal speedKmh,
        int delayMinutes,
        DateTime lastUpdatedUtc)
    {
        if (id == Guid.Empty)
            return TrainLiveLocationErrors.IdRequired;

        if (tripId == Guid.Empty)
            return TrainLiveLocationErrors.TripIdRequired;

        if (latitude < -90 || latitude > 90)
            return TrainLiveLocationErrors.InvalidLatitude;

        if (longitude < -180 || longitude > 180)
            return TrainLiveLocationErrors.InvalidLongitude;

        if (speedKmh < 0 || speedKmh > 999)
            return TrainLiveLocationErrors.InvalidSpeed;

        if (delayMinutes < 0)
            return TrainLiveLocationErrors.InvalidDelay;

        if (lastUpdatedUtc == default)
            return TrainLiveLocationErrors.InvalidUpdateTime;

        return new TrainLiveLocation(
            id,
            tripId,
            currentSegmentId,
            progressPercentage,
            latitude,
            longitude,
            speedKmh,
            delayMinutes,
            DateTime.SpecifyKind(lastUpdatedUtc, DateTimeKind.Utc));
    }
}
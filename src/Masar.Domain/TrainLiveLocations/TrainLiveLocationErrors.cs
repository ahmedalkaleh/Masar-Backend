
using Masar.Domain.Common.Results;

namespace Masar.Domain.TrainLiveLocations;

public static class TrainLiveLocationErrors
{
    public static readonly Error IdRequired =
        Error.Validation("TrainLiveLocation.IdRequired",
            "Location ID is required.");

    public static readonly Error TripIdRequired =
        Error.Validation("TrainLiveLocation.TripIdRequired",
            "Trip ID is required.");

    public static readonly Error InvalidLatitude =
        Error.Validation("TrainLiveLocation.InvalidLatitude",
            "Latitude must be between -90 and 90.");

    public static readonly Error InvalidLongitude =
        Error.Validation("TrainLiveLocation.InvalidLongitude",
            "Longitude must be between -180 and 180.");

    public static readonly Error InvalidSpeed =
        Error.Validation("TrainLiveLocation.InvalidSpeed",
            "Speed must be between 0 and 999 km/h.");

    public static readonly Error InvalidDelay =
        Error.Validation("TrainLiveLocation.InvalidDelay",
            "Delay cannot be negative.");

    public static readonly Error InvalidUpdateTime =
        Error.Validation("TrainLiveLocation.InvalidUpdateTime",
            "Location update time is invalid.");

    public static readonly Error TripNotFound =
        Error.NotFound(
            "TrainLiveLocation.TripNotFound",
            "Trip was not found.");

    public static readonly Error TripNotActive =
        Error.Conflict(
            "TrainLiveLocation.TripNotActive",
            "Cannot update location for a completed or cancelled trip.");

    public static readonly Error SegmentNotFound =
        Error.NotFound(
            "TrainLiveLocation.SegmentNotFound",
            "Route segment was not found.");

    public static readonly Error SegmentNotInTrip =
        Error.Validation(
            "TrainLiveLocation.SegmentNotInTrip",
            "The specified segment does not belong to this trip.");
    public static readonly Error LocationNotFound =
    Error.NotFound(
        "TrainLiveLocation.LocationNotFound",
        "No live location was found for this trip.");
}

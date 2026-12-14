using Masar.Domain.Trips;

namespace Masar.Application.Features.Trips.Dtos;

public sealed record TripSearchResultDto
{
    public Guid TripId { get; init; }
    public Guid TrainId { get; init; }
    public TripStatus Status { get; init; }

    // معلومات محطة الانطلاق المطلوبة للمسافر (قد تكون Origin أو محطة وسيطة)
    public Guid FromStationId { get; init; }
    public string FromStationNameAr { get; init; } = string.Empty;
    public string FromStationNameEn { get; init; } = string.Empty;
    public DateTime DepartureFromSelectedStation { get; init; }

    // معلومات محطة الوصول المطلوبة للمسافر (قد تكون Destination أو محطة وسيطة)
    public Guid ToStationId { get; init; }
    public string ToStationNameAr { get; init; } = string.Empty;
    public string ToStationNameEn { get; init; } = string.Empty;
    public DateTime ArrivalAtSelectedStation { get; init; }

    // معلومات الرحلة الكاملة كمرجع إضافي
    public Guid TripOriginStationId { get; init; }
    public Guid TripDestinationStationId { get; init; }
    public DateTime TripDepartureTime { get; init; }
    public DateTime TripEstimatedArrivalTime { get; init; }

    // سعر التذكرة للوجهة المحددة
    public decimal PricePerTicket { get; init; }
}
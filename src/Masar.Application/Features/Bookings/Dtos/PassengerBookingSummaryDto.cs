using Masar.Domain.Bookings;

namespace Masar.Application.Features.Bookings.Dtos;

public sealed record PassengerBookingSummaryDto
{
    public Guid BookingId { get; init; }
    public string BookingReference { get; init; } = string.Empty;
    public Guid TripId { get; init; }
    public Guid BoardingStationId { get; init; }
    public string BoardingStationNameAr { get; init; } = string.Empty;
    public string BoardingStationNameEn { get; init; } = string.Empty;
    public Guid AlightingStationId { get; init; }
    public string AlightingStationNameAr { get; init; } = string.Empty;
    public string AlightingStationNameEn { get; init; } = string.Empty;
    public DateTime TripDepartureTime { get; init; }
    public decimal TotalPrice { get; init; }
    public PaymentStatus PaymentStatus { get; init; }
    public DateTime ExpiresAt { get; init; }
    public int TicketsCount { get; init; }
}
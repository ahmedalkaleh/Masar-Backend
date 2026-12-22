using Masar.Domain.Bookings;
using Masar.Domain.Tickets;

namespace Masar.Application.Features.Bookings.Dtos;

public sealed record BookingDetailsDto
{
    public Guid BookingId { get; init; }
    public string BookingReference { get; init; } = string.Empty;
    public Guid UserId { get; init; }
    public string Username { get; init; } = string.Empty;
    public Guid TripId { get; init; }
    public Guid BoardingStationId { get; init; }
    public string BoardingStationNameAr { get; init; } = string.Empty;
    public string BoardingStationNameEn { get; init; } = string.Empty;
    public Guid AlightingStationId { get; init; }
    public string AlightingStationNameAr { get; init; } = string.Empty;
    public string AlightingStationNameEn { get; init; } = string.Empty;
    public DateTime TripDepartureTime { get; init; }
    public DateTime TripEstimatedArrivalTime { get; init; }
    public decimal TotalPrice { get; init; }
    public PaymentStatus PaymentStatus { get; init; }
    public DateTime? PaidAt { get; init; }
    public DateTime ExpiresAt { get; init; }
    public List<BookingTicketItemDto> Tickets { get; init; } = [];
}

public sealed record BookingTicketItemDto
{
    public Guid TicketId { get; init; }
    public Guid SeatId { get; init; }
    public string Fullname { get; init; } = string.Empty;

    public string SeatNumber { get; init; } = null!;
    public int StartStopOrder { get; init; }
    public int EndStopOrder { get; init; }
    public decimal Price { get; init; }
    public string? QrcodeHash { get; init; }

    public TicketStatus Status { get; init; }
    public bool IsUsed { get; init; }
}
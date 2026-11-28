namespace Masar.Application.Features.Tickets.Dtos;

public sealed record VerifyBoardingResultDto
{
    public bool IsValid { get; init; }
    public Guid TicketId { get; init; }
    public string BookingReference { get; init; } = string.Empty;
    public Guid TripId { get; init; }
    public Guid SeatId { get; init; }
    public string PassengerFullname { get; init; } = string.Empty;
    public int StartStopOrder { get; init; }
    public int EndStopOrder { get; init; }
    public DateTime BoardedAt { get; init; }
}
using Masar.Domain.Seats;

namespace Masar.Application.Features.Carriages.Dtos;

public sealed record CarriageWithSeatsDto
{
    public Guid CarriageId { get; init; }
    public Guid TrainId { get; init; }
    public int CarriageNumber { get; init; }
    public short TotalSeats { get; init; }
    public List<SeatItemDto> Seats { get; init; } = [];
}

public sealed record SeatItemDto
{
    public Guid SeatId { get; init; }
    public string SeatNumber { get; init; } = null!;
    public string RowNumber { get; init; } = null!;
    public byte ColumnNumber { get; init; }
    public SeatType SeatType { get; init; }
    public bool IsActive { get; init; }
}
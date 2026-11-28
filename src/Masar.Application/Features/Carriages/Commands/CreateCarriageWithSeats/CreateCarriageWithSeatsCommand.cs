using Masar.Application.Features.Carriages.Dtos; // عدّل حسب اسم DTO العربة لديك
using Masar.Domain.Common.Results;
using Masar.Domain.Seats;
using MediatR;

namespace Masar.Application.Features.Carriages.Commands.CreateCarriageWithSeats;

public sealed record CreateCarriageWithSeatsCommand : IRequest<Result<CarriageDto>>
{
    public Guid TrainId { get; init; }
    public int CarriageNumber { get; init; }
    public List<CreateSeatInCarriageCommand> Seats { get; init; } = [];

    public sealed record CreateSeatInCarriageCommand
    {
        public string RowNumber { get; init; } = null!;
        public byte ColumnNumber { get; init; }
        public SeatType SeatType { get; init; }
    }
}
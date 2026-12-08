using Masar.Domain.Common.Results;
using MediatR;
using System;
using System.Collections.Generic;
using System.Text;

namespace Masar.Application.Features.Seats.Commands.CreateSeats
{
    public sealed record CreateSeatsCommand : IRequest<Result<Created>>
    {
        public Guid CarriageId { get; init; }

        public List<CreateSeatItem> Seats { get; init; } = [];
    }

    public sealed record CreateSeatItem
    {
        public string RowNumber { get; init; } = null!;

        public byte ColumnNumber { get; init; }
    }
}

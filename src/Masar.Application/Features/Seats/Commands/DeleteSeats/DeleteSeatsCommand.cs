using Masar.Application.Features.Seats.Dtos;
using Masar.Application.Features.Trips.Commands.CompleteTrip;
using Masar.Domain.Carriages;
using Masar.Domain.Common.Results;
using MediatR;
using Microsoft.EntityFrameworkCore.Metadata.Conventions;
using System;
using System.Collections.Generic;
using System.Text;

namespace Masar.Application.Features.Seats.Commands.DeleteSeats
{
    public sealed record DeleteSeatsCommand : IRequest<Result<Deleted>>
    {
        public List<Guid> SeatIDs { get; set; } = null!;
    }
}

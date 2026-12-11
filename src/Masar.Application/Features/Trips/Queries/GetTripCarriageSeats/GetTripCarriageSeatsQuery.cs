using Masar.Application.Features.Trips.Dtos;
using Masar.Domain.Common.Results;
using MediatR;
using System;
using System.Collections.Generic;
using System.Text;

namespace Masar.Application.Features.Trips.Queries.GetTripCarriageSeats
{
    public sealed record GetTripCarriageSeatsQuery(
    Guid TripId,
    Guid CarriageId
) : IRequest<Result<List<TripCarriageSeatsDto>>>;

}

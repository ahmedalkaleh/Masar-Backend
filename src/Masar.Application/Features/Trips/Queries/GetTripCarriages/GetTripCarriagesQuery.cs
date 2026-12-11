using Masar.Application.Features.Trips.Dtos;
using Masar.Domain.Common.Results;
using MediatR;
using System;
using System.Collections.Generic;
using System.Text;

namespace Masar.Application.Features.Trips.Queries.GetTripCarriages
{
    public sealed record GetTripCarriagesQuery(Guid TripId)
    : IRequest<Result<List<TripCarriagesDto>>>;
}

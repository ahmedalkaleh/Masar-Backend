using Masar.Application.Features.Trips.Dtos;
using Masar.Application.Features.Trips.Queries.GetTripCarriages;
using Masar.Domain.Common.Results;
using MediatR;
using System;
using System.Collections.Generic;
using System.Text;

namespace Masar.Application.Features.Trips.Queries.GetTripCarriagesForPassenger
{
    public sealed record GetTripCarriagesForPassengerQuery(Guid TripId)
    : IRequest<Result<List<TripCarriagesWithDetailsDto>>>;
}

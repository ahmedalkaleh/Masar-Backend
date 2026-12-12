using Masar.Application.Features.Trips.Dtos;
using Masar.Application.Features.Trips.Queries.GetAll;
using Masar.Domain.Common.Results;
using MediatR;
using System;
using System.Collections.Generic;
using System.Text;

namespace Masar.Application.Features.Trips.Queries.GetStaffTrips
{
    public sealed record GetStaffTripsQuery : IRequest<Result<List<TripSummaryDto>>>;
}

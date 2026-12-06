using Masar.Application.Features.Trips.Commands.CreateTrip;
using Masar.Application.Features.Trips.Commands.UnassignStaffFromTrip;
using Masar.Application.Features.Trips.Dtos;
using Masar.Application.Features.TripStaffAssignments.Dtos;
using Masar.Domain.Common.Results;
using MediatR;
using System;
using System.Collections.Generic;
using System.Text;

namespace Masar.Application.Features.TripStaffAssignments.Queries.GetUnassignedStaffForTrip
{
    public sealed record GetUnassignedStaffForTripQuery(Guid TripID) : IRequest<Result<List<StaffDto>>>;

}
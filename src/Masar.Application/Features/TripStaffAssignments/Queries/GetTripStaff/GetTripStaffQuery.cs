using Masar.Application.Features.TripStaffAssignments.Dtos;
using Masar.Application.Features.TripStaffAssignments.Queries.GetUnassignedStaffForTrip;
using Masar.Domain.Common.Results;
using Masar.Domain.Users;
using MediatR;
using System;
using System.Collections.Generic;
using System.Text;

namespace Masar.Application.Features.TripStaffAssignments.Queries.GetTripStaff
{
    public sealed record GetTripStaffQuery(Guid TripID) : IRequest<Result<List<StaffDto>>>;

}

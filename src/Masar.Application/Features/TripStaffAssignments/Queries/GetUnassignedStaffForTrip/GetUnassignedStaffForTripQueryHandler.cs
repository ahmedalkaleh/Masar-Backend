using Masar.Application.Common.Interfaces;
using Masar.Application.Features.TripStaffAssignments.Dtos;
using Masar.Domain.Common.Results;
using Masar.Domain.Trips;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using static Microsoft.EntityFrameworkCore.DbLoggerCategory;

namespace Masar.Application.Features.TripStaffAssignments.Queries.GetUnassignedStaffForTrip
{
    public sealed record GetUnassignedStaffForTripQueryHandler(
        ILogger<GetUnassignedStaffForTripQueryHandler> logger,
        IAppDbContext context) : IRequestHandler<GetUnassignedStaffForTripQuery, Result<List<StaffDto>>>
    {
        private readonly ILogger<GetUnassignedStaffForTripQueryHandler> _logger = logger;
        private readonly IAppDbContext _context = context;


        public async Task<Result<List<StaffDto>>> Handle(GetUnassignedStaffForTripQuery query, CancellationToken ct)
        {

            if (!await _context.Trips.AnyAsync(x => x.Id == query.TripID, ct))
            {
                _logger.LogWarning("Get unassigned staffs for trip aborted. Trip with id {TripId} not found.", query.TripID);
                return TripErrors.TripNotFound;
            }


            var staffs = await (
                from user in _context.Users.AsNoTracking()
                where user.Role == Domain.Identity.Role.Staff

                join assignment in _context.TripStaffAssignments
                    .Where(x => x.TripId == query.TripID && x.IsActive)
                    on user.Id equals assignment.StaffUserId into assignments

                from assignment in assignments.DefaultIfEmpty()

                where assignment == null

                orderby user.Username

                select new StaffDto
                {
                    StaffID = user.Id,
                    Username = user.Username
                }
                ).ToListAsync(ct);


            return staffs;

        }
    }
}
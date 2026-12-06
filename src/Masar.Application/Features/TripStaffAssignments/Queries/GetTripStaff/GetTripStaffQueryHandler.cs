using Masar.Application.Common.Interfaces;
using Masar.Application.Features.TripStaffAssignments.Dtos;
using Masar.Domain.Common.Results;
using Masar.Domain.Trips;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using static Microsoft.EntityFrameworkCore.DbLoggerCategory;

namespace Masar.Application.Features.TripStaffAssignments.Queries.GetTripStaff
{
    public sealed record GetTripStaffQueryHandler(
        ILogger<GetTripStaffQueryHandler> logger,
        IAppDbContext context) : IRequestHandler<GetTripStaffQuery, Result<List<StaffDto>>>
    {
        private readonly ILogger<GetTripStaffQueryHandler> _logger = logger;
        private readonly IAppDbContext _context = context;


        public async Task<Result<List<StaffDto>>> Handle(GetTripStaffQuery query, CancellationToken ct)
        {

            if (await _context.Trips.AnyAsync(x => x.Id == query.TripID, ct))
            {
                _logger.LogWarning("Get staffs for trip aborted. Trip with id {TripId} not found.", query.TripID);
                return TripErrors.TripNotFound;
            }

            var staffs = await _context.Users.AsNoTracking()
                .Where(x => x.Role == Domain.Identity.Role.Staff)
                .Include(x => x.TripStaffAssignments.Where(x => x.TripId == query.TripID))
                .Select(x =>
                new StaffDto
                {
                    StaffID = x.Id,
                    Username = x.Username
                })
                .OrderBy(x => x.Username)
                .ToListAsync(ct);


            return staffs;

        }
    }
}

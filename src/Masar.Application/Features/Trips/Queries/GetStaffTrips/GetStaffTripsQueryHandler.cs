using Masar.Application.Common.Interfaces;
using Masar.Application.Features.Passengers.Queries.GetMyPassengerAccount;
using Masar.Application.Features.Trips.Dtos;
using Masar.Domain.Common.Results;
using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System.Security.Claims;

namespace Masar.Application.Features.Trips.Queries.GetStaffTrips
{
    public class GetStaffTripsQueryHandler(
        IAppDbContext context,
        ILogger<GetStaffTripsQueryHandler> logger,
        IHttpContextAccessor httpContextAccessor) : IRequestHandler<GetStaffTripsQuery, Result<List<TripSummaryDto>>>
    {
        private readonly IAppDbContext _context = context;
        private readonly ILogger<GetStaffTripsQueryHandler> _logger = logger;
        private readonly IHttpContextAccessor _httpContextAccessor = httpContextAccessor;

        public async Task<Result<List<TripSummaryDto>>> Handle(GetStaffTripsQuery query, CancellationToken cancellationToken)
        {

            // 1. Extract the authenticated user's ID from JWT claims.
            var userIdClaim = _httpContextAccessor.HttpContext?
                .User
                .FindFirst(ClaimTypes.NameIdentifier)?
                .Value;

            if (!Guid.TryParse(userIdClaim, out var staffUserId))
            {
                _logger.LogWarning(
                    "Failed to retrieve staff trips because the authenticated user's ID claim is missing or invalid.");

                return Error.Unauthorized(
                    "Invalid_User_Identity",
                    "Unable to identify the authenticated staff member.");
            }


            var trips = await _context.TripStaffAssignments.Where(x => x.StaffUserId == staffUserId && x.IsActive == true).AsNoTracking()
                .Select(x =>
                new TripSummaryDto
                {
                    TripId = x.Trip.Id,
                    OriginStationId = x.Trip.OriginStationId,
                    OriginStationNameAr = x.Trip.OriginStation.NameAr,
                    OriginStationNameEn = x.Trip.OriginStation.NameEn,
                    DestinationStationId = x.Trip.DestinationStationId,
                    DestinationStationNameAr = x.Trip.DestinationStation.NameAr,
                    DestinationStationNameEn = x.Trip.DestinationStation.NameEn,
                    DepartureTime = x.Trip.DepartureTime,
                    TrainName = x.Trip.Train.Name,
                    Status = x.Trip.Status
                })
                .OrderBy(x => x.OriginStationNameAr)
                .ThenBy(x => x.DestinationStationNameAr)
                .ToListAsync(cancellationToken);

            return trips;
        }

    }



}

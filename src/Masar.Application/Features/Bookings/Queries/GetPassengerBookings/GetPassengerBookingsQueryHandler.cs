using Masar.Application.Common.Interfaces;
using Masar.Application.Features.Bookings.Dtos;
using Masar.Domain.Bookings;
using Masar.Domain.Common.Results;
using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System.Security.Claims;

namespace Masar.Application.Features.Bookings.Queries.GetPassengerBookings;

public class GetPassengerBookingsQueryHandler(
    IAppDbContext context,
    ILogger<GetPassengerBookingsQueryHandler> logger,
     IHttpContextAccessor httpContextAccessor)
    : IRequestHandler<GetPassengerBookingsQuery, Result<List<PassengerBookingSummaryDto>>>
{
    private readonly IAppDbContext _context = context;
    private readonly ILogger<GetPassengerBookingsQueryHandler> _logger = logger;
    private readonly IHttpContextAccessor _httpContextAccessor = httpContextAccessor;

    public async Task<Result<List<PassengerBookingSummaryDto>>> Handle(
        GetPassengerBookingsQuery query,
        CancellationToken cancellationToken)
    {

        // 1. Extract the authenticated user's ID from JWT claims.
        var userIdClaim = _httpContextAccessor.HttpContext?
            .User
            .FindFirst(ClaimTypes.NameIdentifier)?
            .Value;

        if (!Guid.TryParse(userIdClaim, out var passengerID))
        {
            _logger.LogWarning(
                "Get bookings for passenger failed because the authenticated user's ID claim is missing or invalid.");

            return Error.Unauthorized(
                "Invalid_User_Identity",
                "Unable to identify the authenticated user.");
        }


        var bookings = await _context.Bookings
            .AsNoTracking()
            .Where(b => b.UserId == passengerID && !b.IsDelete)
            .OrderByDescending(b => b.Trip.DepartureTime)
            .Select(b => new PassengerBookingSummaryDto
            {
                BookingId = b.Id,
                BookingReference = b.BookingReference,
                TripId = b.TripId,
                BoardingStationId = b.BoardingStationId,
                BoardingStationNameAr = b.BoardingStation.NameAr,
                BoardingStationNameEn = b.BoardingStation.NameEn,
                AlightingStationId = b.AlightingStationId,
                AlightingStationNameAr = b.AlightingStation.NameAr,
                AlightingStationNameEn = b.AlightingStation.NameEn,
                TripDepartureTime = b.Trip.DepartureTime,
                TotalPrice = b.TotalPrice,
                PaymentStatus = (b.PaymentStatus == PaymentStatus.Pending) ? DateTime.Now >= b.ExpiresAt ? PaymentStatus.Expired : b.PaymentStatus : b.PaymentStatus,
                ExpiresAt = b.ExpiresAt,
                TicketsCount = b.Tickets.Count(t => !t.IsDelete)
            })
            .ToListAsync(cancellationToken);

        _logger.LogInformation("Retrieved {Count} bookings for passenger {PassengerId}.", bookings.Count, passengerID);
        return bookings;
    }
}
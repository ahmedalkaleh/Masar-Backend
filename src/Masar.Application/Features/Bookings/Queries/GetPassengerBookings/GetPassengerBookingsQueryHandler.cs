using Masar.Application.Common.Interfaces;
using Masar.Application.Features.Bookings.Dtos;
using Masar.Domain.Common.Results;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Masar.Application.Features.Bookings.Queries.GetPassengerBookings;

public class GetPassengerBookingsQueryHandler(
    IAppDbContext context,
    ILogger<GetPassengerBookingsQueryHandler> logger)
    : IRequestHandler<GetPassengerBookingsQuery, Result<List<PassengerBookingSummaryDto>>>
{
    private readonly IAppDbContext _context = context;
    private readonly ILogger<GetPassengerBookingsQueryHandler> _logger = logger;

    public async Task<Result<List<PassengerBookingSummaryDto>>> Handle(
        GetPassengerBookingsQuery query,
        CancellationToken cancellationToken)
    {
        if (query.PassengerId == Guid.Empty)
        {
            return Error.Validation("Passenger.Id.Required", "Passenger ID is required.");
        }

        var bookings = await _context.Bookings
            .AsNoTracking()
            .Where(b => b.UserId == query.PassengerId && !b.IsDelete)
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
                PaymentStatus = b.PaymentStatus,
                ExpiresAt = b.ExpiresAt,
                TicketsCount = b.Tickets.Count(t => !t.IsDelete)
            })
            .ToListAsync(cancellationToken);

        _logger.LogInformation("Retrieved {Count} bookings for passenger {PassengerId}.", bookings.Count, query.PassengerId);
        return bookings;
    }
}
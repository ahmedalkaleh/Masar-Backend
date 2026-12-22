using Masar.Application.Common.Interfaces;
using Masar.Application.Features.Bookings.Dtos;
using Masar.Domain.Bookings;
using Masar.Domain.Common.Results;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Masar.Application.Features.Bookings.Queries.GetBookingById;

public class GetBookingByIdQueryHandler(
    IAppDbContext context,
    ILogger<GetBookingByIdQueryHandler> logger,
    IUser user)
    : IRequestHandler<GetBookingByIdQuery, Result<BookingDetailsDto>>
{
    private readonly IAppDbContext _context = context;
    private readonly ILogger<GetBookingByIdQueryHandler> _logger = logger;
    private readonly IUser _user = user;

    public async Task<Result<BookingDetailsDto>> Handle(
        GetBookingByIdQuery query,
        CancellationToken cancellationToken)
    {
        if (!_user.IsAuthenticated || string.IsNullOrWhiteSpace(_user.Id))
        {
            _logger.LogWarning("GetBookingById aborted: User is not authenticated.");
            return Error.Unauthorized("Auth.Unauthorized", "User must be authenticated to view booking details.");
        }

        if (!Guid.TryParse(_user.Id, out var currentUserId))
        {
            _logger.LogWarning("GetBookingById aborted: Invalid user ID claim '{UserId}'.", _user.Id);
            return Error.Unauthorized("Auth.InvalidUserId", "Invalid user identifier.");
        }

        if (query.BookingId == Guid.Empty)
        {
            return Error.Validation("Booking.Id.Required", "Booking ID is required.");
        }

        DateTime now = DateTime.Now;

        var booking = await _context.Bookings
            .AsNoTracking()
            .Where(b => b.Id == query.BookingId && !b.IsDelete)
            .Select(b => new BookingDetailsDto
            {
                BookingId = b.Id,
                BookingReference = b.BookingReference,
                UserId = b.UserId,
                Username = b.User.Username,
                TripId = b.TripId,
                BoardingStationId = b.BoardingStationId,
                BoardingStationNameAr = b.BoardingStation.NameAr,
                BoardingStationNameEn = b.BoardingStation.NameEn,
                AlightingStationId = b.AlightingStationId,
                AlightingStationNameAr = b.AlightingStation.NameAr,
                AlightingStationNameEn = b.AlightingStation.NameEn,
                TripDepartureTime = b.Trip.DepartureTime,
                TripEstimatedArrivalTime = b.Trip.EstimatedArrivalTime,
                TotalPrice = b.TotalPrice,
                PaymentStatus = (b.PaymentStatus == PaymentStatus.Pending) ? now >= b.ExpiresAt ? PaymentStatus.Expired : b.PaymentStatus : b.PaymentStatus,
                PaidAt = b.PaidAt,
                ExpiresAt = b.ExpiresAt,
                Tickets = b.Tickets
                    .Where(t => !t.IsDelete)
                    .Select(t => new BookingTicketItemDto
                    {
                        TicketId = t.Id,
                        SeatId = t.SeatId,
                        Fullname = t.Fullname,
                        SeatNumber = t.Seat.SeatNumber,
                        StartStopOrder = t.StartStopOrder,
                        EndStopOrder = t.EndStopOrder,
                        Price = t.Price,
                        QrcodeHash = b.PaymentStatus == PaymentStatus.Paid ? t.QrcodeHash : null,
                        Status = (b.PaymentStatus == PaymentStatus.Pending) ? now >= b.ExpiresAt ? Domain.Tickets.TicketStatus.Expired : t.Status : t.Status,
                        IsUsed = t.IsUsed
                    }).ToList()
            })
            .FirstOrDefaultAsync(cancellationToken);

        if (booking is null)
        {
            _logger.LogWarning("Booking details not found for ID {BookingId}.", query.BookingId);
            return BookingErrors.BookingNotFound;
        }

        if (!_user.IsAdmin && booking.UserId != currentUserId)
        {
            _logger.LogWarning(
                "Forbidden booking access: User {CurrentUserId} tried to access Booking {BookingId} owned by User {OwnerUserId}.",
                currentUserId,
                booking.BookingId,
                booking.UserId);

            return Error.Forbidden("Booking.ForbiddenAccess", "You do not have permission to view this booking.");
        }

        return booking;
    }
}

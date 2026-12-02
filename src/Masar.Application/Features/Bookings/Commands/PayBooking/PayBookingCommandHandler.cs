using Masar.Application.Common.Interfaces;
using Masar.Domain.Bookings;
using Masar.Domain.Common.Results;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Masar.Application.Features.Bookings.Commands.PayBooking;

public class PayBookingCommandHandler(
    IAppDbContext context,
    IUser currentUser,
    ILogger<PayBookingCommandHandler> logger)
    : IRequestHandler<PayBookingCommand, Result<Updated>>
{
    private readonly IAppDbContext _context = context;
    private readonly IUser _currentUser = currentUser;
    private readonly ILogger<PayBookingCommandHandler> _logger = logger;

    public async Task<Result<Updated>> Handle(PayBookingCommand command, CancellationToken cancellationToken)
    {
        if (command.BookingId == Guid.Empty)
        {
            return Error.Validation("Booking.Id.Required", "Booking ID is required.");
        }

        if (!_currentUser.IsAuthenticated || string.IsNullOrWhiteSpace(_currentUser.Id))
        {
            return Error.Unauthorized("Auth.Unauthorized", "User is not authenticated.");
        }

        var booking = await _context.Bookings
            .Include(b => b.Tickets)
            .FirstOrDefaultAsync(b => b.Id == command.BookingId && !b.IsDelete, cancellationToken);

        if (booking is null)
        {
            _logger.LogWarning("Payment simulation failed: Booking {BookingId} not found.", command.BookingId);
            return BookingErrors.BookingNotFound;
        }

        // التحقق من ملكية الحجز (مع السماح للـ Admin إن أردت)
        if (booking.UserId.ToString() != _currentUser.Id && !_currentUser.IsAdmin)
        {
            _logger.LogWarning(
                "Unauthorized payment attempt on Booking {BookingId} by User {UserId}.",
                command.BookingId,
                _currentUser.Id);

            return Error.Forbidden("Booking.Payment.Forbidden", "You are not allowed to pay for a booking that does not belong to you.");
        }

        var result = booking.MarkAsPaid(DateTime.UtcNow);
        if (result.IsError)
        {
            _logger.LogWarning("Payment simulation rejected for booking {BookingId}.", command.BookingId);
            return result.Errors;
        }

        foreach (var ticket in booking.Tickets.Where(t => !t.IsDelete))
        {
            var rawPayload = $"{ticket.Id}|{booking.BookingReference}|{booking.TripId}|{ticket.SeatId}|{ticket.Fullname}|{ticket.StartStopOrder}->{ticket.EndStopOrder}";
            using var hmac = new System.Security.Cryptography.HMACSHA256(
                System.Text.Encoding.UTF8.GetBytes("Masar-Secret-Key-Change-In-Config"));
            var signature = Convert.ToHexString(hmac.ComputeHash(System.Text.Encoding.UTF8.GetBytes(rawPayload)));
            var qrToken = $"{rawPayload}|{signature[..16]}";

            ticket.ConfirmAndAssignQrHash(qrToken);
        }

        await _context.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Booking {BookingId} marked as Paid by User {UserId}.", booking.Id, _currentUser.Id);
        return Result.Updated;
    }
}
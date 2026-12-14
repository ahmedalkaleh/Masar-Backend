
using Masar.Application.Common.Interfaces;
using Masar.Domain.Bookings;
using Masar.Domain.Common.Results;
using Masar.Domain.Tickets;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using System.Security.Cryptography;
using System.Text;

namespace Masar.Application.Features.Bookings.Commands.PayBooking;

public class PayBookingCommandHandler(
    IAppDbContext context,
    IConfiguration configuration,
    IUser currentUser,
    ILogger<PayBookingCommandHandler> logger)
    : IRequestHandler<PayBookingCommand, Result<Updated>>
{
    private readonly IAppDbContext _context = context;
    private readonly IUser _currentUser = currentUser;
    private readonly ILogger<PayBookingCommandHandler> _logger = logger;
    private readonly IConfiguration _configuration = configuration;

    public async Task<Result<Updated>> Handle(
        PayBookingCommand command,
        CancellationToken cancellationToken)
    {
        if (command.BookingId == Guid.Empty)
        {
            return Error.Validation(
                "Booking.Id.Required",
                "Booking ID is required.");
        }

        if (!_currentUser.IsAuthenticated ||
            string.IsNullOrWhiteSpace(_currentUser.Id))
        {
            return Error.Unauthorized(
                "Auth.Unauthorized",
                "User is not authenticated.");
        }

        var booking = await _context.Bookings
            .Include(b => b.Tickets)
            .FirstOrDefaultAsync(
                b => b.Id == command.BookingId && !b.IsDelete,
                cancellationToken);

        if (booking is null)
        {
            _logger.LogWarning(
                "Payment simulation failed: Booking {BookingId} not found.",
                command.BookingId);

            return BookingErrors.BookingNotFound;
        }

        if (booking.UserId.ToString() != _currentUser.Id &&
            !_currentUser.IsAdmin)
        {
            _logger.LogWarning(
                "Unauthorized payment attempt on Booking {BookingId} by User {UserId}.",
                command.BookingId,
                _currentUser.Id);

            return Error.Forbidden(
                "Booking.Payment.Forbidden",
                "You are not allowed to pay for a booking that does not belong to you.");
        }


        if (booking.PaymentStatus == PaymentStatus.Paid)
        {
            return Error.Conflict(
                "Booking.AlreadyPaid",
                "Booking is already paid.");
        }

        // Only pending tickets can be paid and confirmed.
        var payableTickets = booking.Tickets
            .Where(t =>
                !t.IsDelete &&
                t.Status == TicketStatus.Pending)
            .ToList();

        if (payableTickets.Count == 0)
        {
            return Error.Conflict(
                "Booking.NoPayableTickets",
                "Booking has no pending tickets to pay for.");
        }

        var result = booking.MarkAsPaid(DateTime.UtcNow);

        if (result.IsError)
        {
            _logger.LogWarning(
                "Payment simulation rejected for booking {BookingId}.",
                booking.Id);

            return result.Errors;
        }

        var secretKey = _configuration["QrCode:SecretKey"]
            ?? "Masar-Secret-Key-Change-In-Config";

        using var hmac = new HMACSHA256(
            Encoding.UTF8.GetBytes(secretKey));

        foreach (var ticket in payableTickets)
        {
            var rawPayload =
                $"{ticket.Id}|{booking.BookingReference}|{booking.TripId}|{ticket.SeatId}|{ticket.Fullname}|{ticket.StartStopOrder}->{ticket.EndStopOrder}";

            var signature = Convert.ToHexString(
                hmac.ComputeHash(Encoding.UTF8.GetBytes(rawPayload)));

            var qrToken = $"{rawPayload}|{signature[..16]}";

            ticket.ConfirmAndAssignQrHash(qrToken);
        }

        await _context.SaveChangesAsync(cancellationToken);

        _logger.LogInformation(
            "Booking {BookingId} marked as Paid by User {UserId}. {TicketCount} tickets confirmed.",
            booking.Id,
            _currentUser.Id,
            payableTickets.Count);

        return Result.Updated;
    }
}

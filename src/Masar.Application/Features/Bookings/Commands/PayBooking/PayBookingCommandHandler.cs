using Masar.Application.Common.Interfaces;
using Masar.Domain.Bookings;
using Masar.Domain.Common.Results;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Masar.Application.Features.Bookings.Commands.PayBooking;

public class PayBookingCommandHandler(
    IAppDbContext context,
    ILogger<PayBookingCommandHandler> logger)
    : IRequestHandler<PayBookingCommand, Result<Updated>>
{
    private readonly IAppDbContext _context = context;
    private readonly ILogger<PayBookingCommandHandler> _logger = logger;

    public async Task<Result<Updated>> Handle(PayBookingCommand command, CancellationToken cancellationToken)
    {
        if (command.BookingId == Guid.Empty)
        {
            return Error.Validation("Booking.Id.Required", "Booking ID is required.");
        }

        var booking = await _context.Bookings
            .FirstOrDefaultAsync(b => b.Id == command.BookingId && !b.IsDelete, cancellationToken);

        if (booking is null)
        {
            _logger.LogWarning("Payment simulation failed: Booking {BookingId} not found.", command.BookingId);
            return BookingErrors.BookingNotFound; // تأكد من وجوده في BookingErrors أو استبدله بـ Error.NotFound
        }

        var result = booking.MarkAsPaid(DateTime.UtcNow);

        foreach (var ticket in booking.Tickets.Where(t => !t.IsDelete))
        {
            var rawPayload = $"{ticket.Id}|{booking.BookingReference}|{booking.TripId}|{ticket.SeatId}|{ticket.Fullname}|{ticket.StartStopOrder}->{ticket.EndStopOrder}";
            using var hmac = new System.Security.Cryptography.HMACSHA256(
                System.Text.Encoding.UTF8.GetBytes("Masar-Secret-Key-Change-In-Config"));
            var signature = Convert.ToHexString(hmac.ComputeHash(System.Text.Encoding.UTF8.GetBytes(rawPayload)));
            var qrToken = $"{rawPayload}|{signature[..16]}";

            ticket.ConfirmAndAssignQrHash(qrToken);
        }

        if (result.IsError)
        {
            _logger.LogWarning("Payment simulation rejected for booking {BookingId}.", command.BookingId);
            return result.Errors;
        }

        await _context.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Booking {BookingId} marked as Paid.", booking.Id);
        return Result.Updated;
    }
}
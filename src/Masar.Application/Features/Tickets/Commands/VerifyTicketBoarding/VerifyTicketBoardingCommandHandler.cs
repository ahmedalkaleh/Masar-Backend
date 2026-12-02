using System.Security.Cryptography;
using System.Text;
using Masar.Application.Common.Interfaces;
using Masar.Application.Features.Trips.Common;
using Masar.Application.Features.Tickets.Dtos;
using Masar.Domain.Bookings;
using Masar.Domain.Common.Results;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace Masar.Application.Features.Tickets.Commands.VerifyTicketBoarding;

public class VerifyTicketBoardingCommandHandler(
    IAppDbContext context,
    IConfiguration configuration,
    IUser currentUserService,
    ILogger<VerifyTicketBoardingCommandHandler> logger)
    : IRequestHandler<VerifyTicketBoardingCommand, Result<VerifyBoardingResultDto>>
{
    private readonly IAppDbContext _context = context;
    private readonly IConfiguration _configuration = configuration;
    private readonly IUser _currentUserService = currentUserService;
    private readonly ILogger<VerifyTicketBoardingCommandHandler> _logger = logger;

    public async Task<Result<VerifyBoardingResultDto>> Handle(
        VerifyTicketBoardingCommand command,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(command.QrcodeHash))
        {
            return Error.Validation("Ticket.QrCode.Required", "QR code hash is required.");
        }

        // الشكل المتوقع: payload|signature (حيث payload يحتوي 6 أجزاء مفصولة بـ |)
        var lastPipeIndex = command.QrcodeHash.LastIndexOf('|');
        if (lastPipeIndex <= 0)
        {
            _logger.LogWarning("Invalid QR format received.");
            return Error.Validation("Ticket.QrCode.InvalidFormat", "Invalid QR code format.");
        }

        var rawPayload = command.QrcodeHash[..lastPipeIndex];
        var providedSignature = command.QrcodeHash[(lastPipeIndex + 1)..];

        var secretKey = _configuration["QrCode:SecretKey"] ?? "Masar-Secret-Key-Change-In-Config";
        using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(secretKey));
        var computedFullHex = Convert.ToHexString(hmac.ComputeHash(Encoding.UTF8.GetBytes(rawPayload)));
        var expectedSignature = computedFullHex[..Math.Min(16, computedFullHex.Length)];

        if (!string.Equals(providedSignature, expectedSignature, StringComparison.OrdinalIgnoreCase))
        {
            _logger.LogWarning("QR signature mismatch.");
            return Error.Conflict("Ticket.QrCode.InvalidSignature", "QR code signature is invalid.");
        }

        var payloadParts = rawPayload.Split('|');
        if (payloadParts.Length < 6 || !Guid.TryParse(payloadParts[0], out var ticketId))
        {
            return Error.Validation("Ticket.QrCode.InvalidPayload", "QR code payload is corrupted.");
        }

        var ticket = await _context.Tickets
            .Include(t => t.Booking)
            .FirstOrDefaultAsync(t => t.Id == ticketId && !t.IsDelete, cancellationToken);

        if (ticket is null || ticket.Booking is null || ticket.Booking.IsDelete)
        {
            _logger.LogWarning("Boarding verification failed: Ticket {TicketId} not found.", ticketId);
            return Error.NotFound("Ticket.NotFound", "Ticket or associated booking was not found.");
        }

        // التحقق من أن المستخدم الحالي Admin أو Staff مكلّف برحلة هذا الحجز
        var staffCheck = await TripStaffAssignmentChecker.EnsureAssignedAsync(
            _context,
            ticket.Booking.TripId,
            _currentUserService.Id,
            _currentUserService.IsAdmin,
            cancellationToken);

        if (staffCheck.IsError)
        {
            _logger.LogWarning(
                "Boarding verification forbidden: User {UserId} is not authorized for Trip {TripId}.",
                _currentUserService.Id,
                ticket.Booking.TripId);

            return staffCheck.Errors;
        }

        if (ticket.Booking.PaymentStatus != PaymentStatus.Paid)
        {
            _logger.LogWarning("Boarding verification failed: Booking {BookingId} is not paid.", ticket.BookingId);
            return Error.Conflict("Booking.NotPaid", "Booking has not been paid.");
        }

        if (!string.Equals(ticket.QrcodeHash, command.QrcodeHash, StringComparison.Ordinal))
        {
            return Error.Conflict("Ticket.QrCode.Mismatch", "QR code does not match ticket record.");
        }

        var nowUtc = DateTime.UtcNow;
        var boardResult = ticket.MarkAsBoarded(nowUtc);
        if (boardResult.IsError)
        {
            return boardResult.Errors;
        }

        await _context.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Ticket {TicketId} verified and boarded at {BoardedAt}.", ticket.Id, nowUtc);

        return new VerifyBoardingResultDto
        {
            IsValid = true,
            TicketId = ticket.Id,
            BookingReference = ticket.Booking.BookingReference,
            TripId = ticket.Booking.TripId,
            SeatId = ticket.SeatId,
            PassengerFullname = ticket.Fullname,
            StartStopOrder = ticket.StartStopOrder,
            EndStopOrder = ticket.EndStopOrder,
            BoardedAt = nowUtc
        };
    }
}
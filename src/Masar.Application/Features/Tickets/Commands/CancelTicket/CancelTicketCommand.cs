using Masar.Application.Common.Interfaces;
using Masar.Application.Features.Bookings.Commands.PayBooking;
using Masar.Domain.Bookings;
using Masar.Domain.Common.Results;
using Masar.Domain.Tickets;
using Masar.Domain.Trips;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;

namespace Masar.Application.Features.Tickets.Commands.CancelTicket
{
    public record CancelTicketCommand(Guid TicketId)
    : IRequest<Result<Updated>>;

    

    public sealed class CancelTicketCommandHandler(
        ILogger<CancelTicketCommandHandler> logger,
        IAppDbContext context,
        IUser currentUser)
        : IRequestHandler<CancelTicketCommand, Result<Updated>>
    {
        private readonly ILogger<CancelTicketCommandHandler> _logger = logger;
        private readonly IAppDbContext _context = context;
        private readonly IUser _currentUser = currentUser;

        public async Task<Result<Updated>> Handle(
            CancelTicketCommand request,
            CancellationToken ct)
        {
            // Validate authentication.
            if (!_currentUser.IsAuthenticated || _currentUser.Id is null)
            {
                return Error.Unauthorized(
                    "Auth.Unauthorized",
                    "Authentication is required.");
            }

            // Load ticket, booking, trip and trip stops.
            var ticket = await _context.Tickets
                .Include(t => t.Booking)
                    .ThenInclude(b => b.Trip)
                        .ThenInclude(t => t.TripStops)
                .FirstOrDefaultAsync(
                    t => t.Id == request.TicketId && !t.IsDelete,
                    ct);

            if (ticket is null)
            {
                _logger.LogWarning(
                    "Cancel ticket aborted: Ticket '{TicketId}' not found.",
                    request.TicketId);

                return Error.NotFound(
                    "Ticket.NotFound",
                    "Ticket was not found.");
            }

            var booking = ticket.Booking;

            if (booking is null || booking.IsDelete)
            {
                return Error.NotFound(
                    "Booking.NotFound",
                    "Booking was not found.");
            }

            // Check ownership. Admin can cancel any ticket.
            if (!_currentUser.IsAdmin &&
                booking.UserId.ToString() != _currentUser.Id)
            {
                _logger.LogWarning(
                    "Cancel ticket forbidden: User '{UserId}' attempted to cancel Ticket '{TicketId}'.",
                    _currentUser.Id,
                    request.TicketId);

                return Error.Forbidden(
                    "Ticket.Cancel.Forbidden",
                    "You are not allowed to cancel this ticket.");
            }

            var trip = booking.Trip;

            if (trip is null ||
                trip.IsDelete ||
                trip.Status == TripStatus.Cancelled)
            {
                return Error.Conflict(
                    "Ticket.TripUnavailable",
                    "The trip is unavailable.");
            }

            // Get the boarding station departure time.
            DateTime boardingDepartureTime;

            if (booking.BoardingStationId == trip.OriginStationId)
            {
                boardingDepartureTime = trip.DepartureTime;
            }
            else
            {
                var boardingStop = trip.TripStops
                    .FirstOrDefault(s =>
                        !s.IsDelete &&
                        s.StationId == booking.BoardingStationId);

                if (boardingStop is null)
                {
                    return Error.Validation(
                        "Ticket.BoardingStationInvalid",
                        "The boarding station does not belong to this trip.");
                }

                boardingDepartureTime =
                    boardingStop.ScheduledDeparture;
            }

            // Cancellation is not allowed after boarding departure.
            if (DateTime.UtcNow >= boardingDepartureTime)
            {
                return Error.Conflict(
                    "Ticket.CancellationDeadlinePassed",
                    "The ticket cannot be cancelled after the boarding departure time.");
            }

            // Apply domain cancellation rules.
            var cancelResult = ticket.Cancel();

            if (cancelResult.IsError)
                return cancelResult.Errors;

            await _context.SaveChangesAsync(ct);

            _logger.LogInformation(
                "Ticket '{TicketId}' cancelled successfully by User '{UserId}'.",
                request.TicketId,
                _currentUser.Id);

            return Result.Updated;
        }
    }

}

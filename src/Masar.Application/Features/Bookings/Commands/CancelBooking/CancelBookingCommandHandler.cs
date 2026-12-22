using Masar.Application.Common.Interfaces;
using Masar.Domain.Bookings;
using Masar.Domain.Common.Results;
using Masar.Domain.Common.Results.Abstractions;
using Masar.Domain.Tickets;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System.Net.Sockets;

namespace Masar.Application.Features.Bookings.Commands.CancelBooking
{
    public class CancelBookingCommandHandler(
    IAppDbContext context,
    IUser currentUser,
    ILogger<CancelBookingCommandHandler> logger)
    : IRequestHandler<CancelBookingCommand, Result<Updated>>
    {
        private readonly IAppDbContext _context = context;
        private readonly IUser _currentUser = currentUser;
        private readonly ILogger<CancelBookingCommandHandler> _logger = logger;

        public async Task<Result<Updated>> Handle(
            CancelBookingCommand command,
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
                .Include(b => b.Trip)
                    .ThenInclude(t => t.TripStops)
                .FirstOrDefaultAsync(
                    b => b.Id == command.BookingId && !b.IsDelete,
                    cancellationToken);

            if (booking is null)
            {
                _logger.LogWarning(
                    "Cancellation failed: Booking {BookingId} not found.",
                    command.BookingId);

                return BookingErrors.BookingNotFound;
            }

            if (booking.UserId.ToString() != _currentUser.Id &&
                !_currentUser.IsAdmin)
            {
                _logger.LogWarning(
                    "Unauthorized cancellation attempt on Booking {BookingId} by User {UserId}.",
                    command.BookingId,
                    _currentUser.Id);

                return Error.Forbidden(
                    "Booking.Cancel.Forbidden",
                    "You are not allowed to cancel a booking that does not belong to you.");
            }

            var tickets = booking.Tickets
                .Where(t => !t.IsDelete)
                .ToList();

            if (tickets.Count == 0)
            {
                return Error.Conflict(
                    "Booking.NoTickets",
                    "Booking has no active tickets to cancel.");
            }

            if (tickets.Any(t =>
                    t.IsUsed ||
                    t.Status == TicketStatus.Used ||
                    t.Status == TicketStatus.Arrived))
            {
                return Error.Conflict(
                    "Booking.ContainsUsedTickets",
                    "Booking cannot be cancelled because it contains used tickets.");
            }

            var trip = booking.Trip;

            if (trip is null ||
                trip.IsDelete ||
                trip.Status == Domain.Trips.TripStatus.Cancelled ||
                trip.Status == Domain.Trips.TripStatus.Completed)
            {
                return Error.Conflict(
                    "Booking.TripUnavailable",
                    "Booking cannot be cancelled because its trip is unavailable.");
            }

            var boardingDepartureTime = trip.DepartureTime;

            if (booking.BoardingStationId != trip.OriginStationId)
            {
                var boardingStop = trip.TripStops
                    .FirstOrDefault(s =>
                        !s.IsDelete &&
                        s.StationId == booking.BoardingStationId);

                if (boardingStop is null)
                {
                    return Error.Conflict(
                        "Booking.BoardingStationInvalid",
                        "Booking boarding station was not found in the trip.");
                }

                boardingDepartureTime = boardingStop.ScheduledDeparture;
            }

            if (DateTime.Now >= boardingDepartureTime)
            {
                return Error.Conflict(
                    "Booking.CancellationDeadlinePassed",
                    "Booking cannot be cancelled after the boarding departure time.");
            }

            foreach (var ticket in tickets)
            {
                var result = ticket.Cancel();

                if (result.IsError)
                {
                    _logger.LogWarning(
                        "Cancellation rejected for Ticket {TicketId} in Booking {BookingId}.",
                        ticket.Id,
                        booking.Id);

                    return result.Errors;
                }
            }

            var cancelResult = booking.MarkAsCancelled();

            if (cancelResult.IsError)
            {
                _logger.LogWarning(
                    "Cancellation rejected for Booking {BookingId}.",
                    booking.Id);

                return cancelResult.Errors;
            }


            await _context.SaveChangesAsync(cancellationToken);

            _logger.LogInformation(
                "Booking {BookingId} and {TicketCount} tickets cancelled by User {UserId}.",
                booking.Id,
                tickets.Count,
                _currentUser.Id);

            return Result.Updated;
        }


    }
}

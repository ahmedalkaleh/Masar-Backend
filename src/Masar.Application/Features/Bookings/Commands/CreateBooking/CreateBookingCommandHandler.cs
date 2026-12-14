using Masar.Application.Common.Interfaces;
using Masar.Application.Features.Bookings.Dtos;
using Masar.Application.Features.Bookings.Mappers;
using Masar.Domain.Bookings;
using Masar.Domain.Common.Results;
using Masar.Domain.RouteTemplateStops;
using Masar.Domain.Tickets;
using Masar.Domain.Trips;
using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System.Security.Claims;

namespace Masar.Application.Features.Bookings.Commands.CreateBooking;

public class CreateBookingCommandHandler(
    IAppDbContext context,
    ISeatAvailabilityService seatAvailabilityService,
    ILogger<CreateBookingCommandHandler> logger,
    IHttpContextAccessor httpContextAccessor)

    : IRequestHandler<CreateBookingCommand, Result<BookingDto>>
{
    private readonly IAppDbContext _context = context;
    private readonly ISeatAvailabilityService _seatAvailabilityService = seatAvailabilityService;
    private readonly ILogger<CreateBookingCommandHandler> _logger = logger;
    private readonly IHttpContextAccessor _httpContextAccessor = httpContextAccessor;

    public async Task<Result<BookingDto>> Handle(
        CreateBookingCommand command,
        CancellationToken cancellationToken)
    {

        // 1. Extract the authenticated user's ID from JWT claims.
        var userIdClaim = _httpContextAccessor.HttpContext?
            .User
            .FindFirst(ClaimTypes.NameIdentifier)?
            .Value;

        if (!Guid.TryParse(userIdClaim, out var userId))
        {
            _logger.LogWarning(
                "Create booking failed because the authenticated user's ID claim is missing or invalid.");

            return Error.Unauthorized(
                "Invalid_User_Identity",
                "Unable to identify the authenticated user.");
        }


        // 1. Validate user.
        var userExists = await _context.Users
            .AnyAsync(x => x.Id == userId, cancellationToken);

        if (!userExists)
        {
            _logger.LogWarning("Booking creation aborted: User {UserId} not found.", userId);
            return BookingErrors.UserNotFound;
        }

        // 2. Validate stations.
        if (command.BoardingStationId == command.AlightingStationId)
        {
            return BookingErrors.SameBoardingAndAlightingStation;
        }

        // 3. Validate requested tickets.
        if (command.Tickets is null || command.Tickets.Count == 0)
        {
            _logger.LogWarning("Booking creation aborted: No tickets were provided.");
            return BookingErrors.NoTicketsProvided;
        }

        var requestedSeatIds = command.Tickets
            .Select(x => x.SeatId)
            .ToList();

        if (requestedSeatIds.Distinct().Count() != requestedSeatIds.Count)
        {
            _logger.LogWarning("Booking creation aborted: Duplicate seat IDs were provided.");
            return BookingErrors.DuplicateSeat;
        }

        // 4. Load active trip and its intermediate stops.
        var trip = await _context.Trips
            .AsNoTracking()
            .Include(x => x.TripStops)
            .FirstOrDefaultAsync(x => x.Id == command.TripId && !x.IsDelete, cancellationToken);

        if (trip is null)
        {
            return BookingErrors.TripNotFound;
        }

        if (trip.Status == TripStatus.Cancelled || trip.Status == TripStatus.Completed)
        {
            _logger.LogWarning("Booking creation aborted: Trip {TripId} has status {Status}.", command.TripId, trip.Status);
            return BookingErrors.TripHasDeparted;
        }

        // 5. Build the complete route using active stops only.
        var sortedStops = trip.TripStops
            .Where(x => !x.IsDelete)
            .OrderBy(x => x.StopOrder)
            .ToList();

        for (var i = 0; i < sortedStops.Count; i++)
        {
            if (sortedStops[i].StopOrder != i + 1)
            {
                _logger.LogWarning("Booking creation aborted: Trip {TripId} has invalid stop ordering.", command.TripId);
                return BookingErrors.InvalidRouteStationsSequence;
            }
        }

        var orderedStationIds = new List<Guid> { trip.OriginStationId };
        orderedStationIds.AddRange(sortedStops.Select(x => x.StationId));
        orderedStationIds.Add(trip.DestinationStationId);

        // 6. Find boarding and alighting positions (using StationId).
        var startStop = orderedStationIds.IndexOf(command.BoardingStationId);
        var endStop = orderedStationIds.IndexOf(command.AlightingStationId);

        if (startStop < 0)
        {
            _logger.LogWarning("Booking creation aborted: Boarding station {BoardingStationId} not in trip {TripId}.", command.BoardingStationId, command.TripId);
            return BookingErrors.BoardingStationNotInTrip;
        }

        if (endStop < 0)
        {
            _logger.LogWarning("Booking creation aborted: Alighting station {AlightingStationId} not in trip {TripId}.", command.AlightingStationId, command.TripId);
            return BookingErrors.AlightingStationIdNotInTrip;
        }

        if (endStop <= startStop)
        {
            _logger.LogWarning("Booking creation aborted: Invalid station sequence.");
            return BookingErrors.InvalidRouteStationsSequence;
        }

        var boardingDepartureTime = startStop == 0
            ? trip.DepartureTime
            : sortedStops[startStop - 1].ScheduledDeparture;

        if (DateTime.UtcNow >= boardingDepartureTime)
        {
            return BookingErrors.TripHasDeparted;
        }

        var startStopOrder = startStop;
        var endStopOrder = endStop;

        // 7. Calculate the price for the requested route segment.
        const decimal priceOf1Km = 1000m;
        decimal pricePerTicket = 0m;

        var routeSegments = await _context.RouteSegments
            .AsNoTracking()
            .Where(x =>
                orderedStationIds.Contains(x.FirstStationId) &&
                orderedStationIds.Contains(x.SecondStationId))
            .ToListAsync(cancellationToken);

        for (var i = startStop; i < endStop; i++)
        {
            var fromStationId = orderedStationIds[i];
            var toStationId = orderedStationIds[i + 1];

            var segment = routeSegments.FirstOrDefault(x =>
                (x.FirstStationId == fromStationId && x.SecondStationId == toStationId) ||
                (x.FirstStationId == toStationId && x.SecondStationId == fromStationId));

            if (segment is null)
            {
                _logger.LogWarning("Route segment not found between {FromStationId} and {ToStationId}.", fromStationId, toStationId);
                return RouteTemplateStopErrors.RouteSegmentNotFound;
            }

            pricePerTicket += segment.DistanceKm * priceOf1Km;
        }

        // 8. Verify every requested seat is available for this trip and segment.
        foreach (var requestedTicket in command.Tickets)
        {
            var isAvailable = await _seatAvailabilityService.IsSeatAvailableAsync(
                command.TripId,
                requestedTicket.SeatId,
                command.BoardingStationId,
                command.AlightingStationId,
                cancellationToken);

            if (!isAvailable)
            {
                _logger.LogWarning("Booking creation aborted: Seat {SeatId} is unavailable.", requestedTicket.SeatId);
                return BookingErrors.SeatNotAvailable;
            }
        }

        // 9. Create ticket objects.
        List<Ticket> tickets = [];

        foreach (var requestedTicket in command.Tickets)
        {
            var createTicketResult = Ticket.Create(
                Guid.NewGuid(),
                requestedTicket.SeatId,
                requestedTicket.Fullname,
                startStopOrder,
                endStopOrder,
                pricePerTicket);

            if (createTicketResult.IsError)
            {
                _logger.LogWarning("Failed to create ticket for seat {SeatId}.", requestedTicket.SeatId);
                return createTicketResult.Errors;
            }

            tickets.Add(createTicketResult.Value);
        }

        // 10. Create booking with 15-minute expiration window.
        var bookingReference = $"PNR-{Guid.NewGuid().ToString("N")[..8].ToUpperInvariant()}";
        var totalPrice = tickets.Sum(x => x.Price);
        var expiresAt = DateTime.UtcNow.AddMinutes(15);

        var createBookingResult = Booking.Create(
            Guid.NewGuid(),
            bookingReference,
            userId,
            command.TripId,
            command.BoardingStationId,
            command.AlightingStationId,
            totalPrice,
            expiresAt,
            tickets);

        if (createBookingResult.IsError)
        {
            return createBookingResult.Errors;
        }

        var booking = createBookingResult.Value;

        // 11. Persist the booking and its tickets together.
        await _context.Bookings.AddAsync(booking, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Booking {BookingId} created with reference {BookingReference}, expires at {ExpiresAt}.", booking.Id, booking.BookingReference, booking.ExpiresAt);

        return booking.ToDto();
    }
}
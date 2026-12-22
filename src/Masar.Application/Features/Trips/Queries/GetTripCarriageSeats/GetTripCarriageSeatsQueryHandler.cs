using Masar.Application.Common.Interfaces;
using Masar.Application.Features.Trips.Dtos;
using Masar.Domain.Bookings;
using Masar.Domain.Common.Results;
using Masar.Domain.Tickets;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Masar.Application.Features.Trips.Queries.GetTripCarriageSeats
{
    public sealed class GetTripCarriageSeatsQueryHandler(
    IAppDbContext context,
    ILogger<GetTripCarriageSeatsQueryHandler> logger)
    : IRequestHandler<GetTripCarriageSeatsQuery, Result<List<TripCarriageSeatsDto>>>
    {
        private readonly IAppDbContext _context = context;
        private readonly ILogger<GetTripCarriageSeatsQueryHandler> _logger = logger;

        public async Task<Result<List<TripCarriageSeatsDto>>> Handle(
            GetTripCarriageSeatsQuery query,
            CancellationToken ct)
        {
            var now = DateTime.Now;

            var result = await _context.Trips
                .Where(t => t.Id == query.TripId && !t.IsDelete)
                .SelectMany(t => t.Train.Carriages
                    .Where(c => c.Id == query.CarriageId && !c.IsDelete)
                    .Select(c =>
                        c.Seats
                            .Where(s => !s.IsDelete)
                            .OrderBy(s => s.RowNumber)
                            .ThenBy(s => s.ColumnNumber)
                            .Select(s => new TripCarriageSeatsDto
                            {
                                SeatID = s.Id,
                                RowNumber = s.RowNumber,
                                ColumnNumber = s.ColumnNumber,

                                Status = s.Tickets
                                        .Where(ticket =>
                                            !ticket.IsDelete &&
                                            ticket.Booking.TripId == t.Id &&
                                            !ticket.Booking.IsDelete)
                                        .OrderByDescending(ticket =>
                                            ticket.Booking.PaymentStatus != PaymentStatus.Pending ||
                                            ticket.Booking.ExpiresAt > now)
                                        .ThenByDescending(ticket => ticket.Booking.CreatedAt)
                                        .Select(ticket =>
                                            ticket.Booking.PaymentStatus == PaymentStatus.Pending &&
                                            ticket.Booking.ExpiresAt <= now
                                                ? TicketStatus.Expired
                                                : ticket.Status)
                                        .Select(status => (TicketStatus?)status)
                                        .FirstOrDefault()
                            })
                            .ToList()
                    ))
                .FirstOrDefaultAsync(ct);


            if (result is null)
            {
                _logger.LogWarning(
                    "Get trip carriage seats aborted: Carriage '{CarriageId}' does not belong to Trip '{TripId}', or the trip/carriage was not found.",
                    query.CarriageId,
                    query.TripId);

                return Error.NotFound(
                    "Trip.CarriageNotFound",
                    "The specified carriage was not found in the requested trip.");
            }

            return result;
        }
    }


}

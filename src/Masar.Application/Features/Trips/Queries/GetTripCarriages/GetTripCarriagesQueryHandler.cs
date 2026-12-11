using Masar.Application.Common.Interfaces;
using Masar.Application.Features.Trips.Dtos;
using Masar.Domain.Common.Results;
using Masar.Domain.Tickets;
using Masar.Domain.Trips;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Masar.Application.Features.Trips.Queries.GetTripCarriages
{
    public sealed class GetTripCarriagesQueryHandler(
    IAppDbContext context,
    ILogger<GetTripCarriagesQueryHandler> logger)
    : IRequestHandler<GetTripCarriagesQuery, Result<List<TripCarriagesDto>>>
    {
        private readonly IAppDbContext _context = context;
        private readonly ILogger<GetTripCarriagesQueryHandler> _logger = logger;

        public async Task<Result<List<TripCarriagesDto>>> Handle(
            GetTripCarriagesQuery query,
            CancellationToken ct)
        {
            var result = await _context.Trips
                .Where(t => t.Id == query.TripId && !t.IsDelete)
                .Select(t => t.Train.Carriages
                        .Where(c => !c.IsDelete)
                        .Select(c => new TripCarriagesDto
                        {
                            CarriageID = c.Id,
                            CarriageNumber = c.CarriageNumber,

                            TotalSeats = c.Seats.Count(s => !s.IsDelete),

                            ConfirmedSeats = c.Seats
                                .SelectMany(s => s.Tickets)
                                .Count(ticket =>
                                    !ticket.IsDelete &&
                                    ticket.Booking.TripId == t.Id &&
                                    ticket.Status == TicketStatus.Confirmed),

                            UsedSeats = c.Seats
                                .SelectMany(s => s.Tickets)
                                .Count(ticket =>
                                    !ticket.IsDelete &&
                                    ticket.Booking.TripId == t.Id &&
                                    ticket.Status == TicketStatus.Used)
                        })
                        .OrderBy(x => x.CarriageNumber)
                        .ToList()
                 )
                .FirstOrDefaultAsync(ct);

            if (result is null)
            {
                _logger.LogWarning(
                    "Get trip carriages aborted: Trip '{TripId}' not found.",
                    query.TripId);

                return TripErrors.TripNotFound;
            }

            return result;
        }
    }


}

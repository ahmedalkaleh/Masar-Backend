using Masar.Application.Common.Interfaces;
using Masar.Application.Features.Trips.Dtos;
using Masar.Domain.Common.Results;
using Masar.Domain.Tickets;
using Masar.Domain.Trips;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Masar.Application.Features.Trips.Queries.GetTripCarriagesForPassenger
{
    public sealed class GetTripCarriagesForPassengerQueryHandler(
   IAppDbContext context,
   ILogger<GetTripCarriagesForPassengerQueryHandler> logger)
   : IRequestHandler<GetTripCarriagesForPassengerQuery, Result<List<TripCarriagesWithDetailsDto>>>
    {
        private readonly IAppDbContext _context = context;
        private readonly ILogger<GetTripCarriagesForPassengerQueryHandler> _logger = logger;

        public async Task<Result<List<TripCarriagesWithDetailsDto>>> Handle(
            GetTripCarriagesForPassengerQuery query,
            CancellationToken ct)
        {
            var result = await _context.Trips
                .Where(t => t.Id == query.TripId && !t.IsDelete)
                .Select(t => t.Train.Carriages
                        .Where(c => !c.IsDelete)
                        .Select(c => new TripCarriagesWithDetailsDto
                        {
                            CarriageID = c.Id,
                            CarriageNumber = c.CarriageNumber,

                            TotalSeats = c.Seats.Count(s => !s.IsDelete),

                            BookedSeats = c.Seats
                                .SelectMany(s => s.Tickets)
                                .Count(ticket =>
                                    !ticket.IsDelete &&
                                    ticket.Booking.TripId == t.Id &&
                                    (ticket.Status == TicketStatus.Pending ||
                                    ticket.Status == TicketStatus.Confirmed ||
                                    ticket.Status == TicketStatus.Used 
                                    ))
                
                        })
                        .OrderBy(x => x.CarriageNumber)
                        .ToList()
                 )
                .FirstOrDefaultAsync(ct);

            if (result is null)
            {
                _logger.LogWarning(
                    "Get trip carriages for passenger aborted: Trip '{TripId}' not found.",
                    query.TripId);

                return TripErrors.TripNotFound;
            }

            return result;
        }
    }



}

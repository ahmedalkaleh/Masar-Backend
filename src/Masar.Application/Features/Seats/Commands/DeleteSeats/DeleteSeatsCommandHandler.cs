using Masar.Application.Common.Interfaces;
using Masar.Domain.Common.Results;
using Masar.Domain.Seats;
using Masar.Domain.Tickets;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Masar.Application.Features.Seats.Commands.DeleteSeats
{
    public class DeleteSeatsCommandHandler(IAppDbContext context, ILogger<DeleteSeatsCommandHandler> logger) : IRequestHandler<DeleteSeatsCommand, Result<Deleted>>
    {
        private readonly IAppDbContext _context = context;
        private readonly ILogger<DeleteSeatsCommandHandler> _logger = logger;

        public async Task<Result<Deleted>> Handle(
        DeleteSeatsCommand command,
        CancellationToken ct)
        {

            if (command.SeatIDs is null || command.SeatIDs.Count == 0)
            {
                _logger.LogWarning(
                    "Delete seats aborted: No seat IDs were provided.");

                return Error.Validation(
                    "Seats.EmptySelection",
                    "At least one seat ID must be provided.");
            }

            var seatIds = command.SeatIDs.Distinct().ToList();

            var seats = await _context.Seats
                .Include(x => x.Tickets)
                .Where(x => seatIds.Contains(x.Id))
                .ToListAsync(ct);

            if (seats.Count != seatIds.Count)
            {
                var foundSeatIds = seats.Select(x => x.Id).ToHashSet();
                var missingSeatIds = seatIds
                    .Where(id => !foundSeatIds.Contains(id))
                    .ToList();

                _logger.LogWarning(
                    "Delete seats aborted: The following seat IDs were not found: {SeatIds}.",
                    missingSeatIds);

                return SeatErrors.SeatsNotFound;
            }

            var seatsWithActiveTickets = seats
                .Where(seat => seat.Tickets.Any(ticket =>
                    !ticket.IsDelete &&
                    (ticket.Status == TicketStatus.Pending ||
                     ticket.Status == TicketStatus.Confirmed ||
                     ticket.Status == TicketStatus.Used)))
                .ToList();

            if (seatsWithActiveTickets.Count > 0)
            {
                var blockedSeatIds = seatsWithActiveTickets
                    .Select(x => x.Id)
                    .ToList();

                _logger.LogWarning(
                    "Delete seats aborted: Seats {SeatIds} contain active tickets.",
                    blockedSeatIds);

                return SeatErrors.SeatsHaveActiveTickets;
            }


            _context.Seats.RemoveRange(seats);

            await _context.SaveChangesAsync(ct);


            _logger.LogInformation("Seats deleted successfully.");

            return Result.Deleted;

        }

    }


}

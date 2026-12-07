using Masar.Application.Common.Interfaces;
using Masar.Domain.Carriages;
using Masar.Domain.Common.Results;
using Masar.Domain.Tickets;
using Masar.Domain.Trips;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Masar.Domain.Tickets;

namespace Masar.Application.Features.Carriages.Commands.DeleteCarriage
{
    public class DeleteCarriageCommandHandler(IAppDbContext context, ILogger<DeleteCarriageCommandHandler> logger) : IRequestHandler<DeleteCarriageCommand, Result<Deleted>>
    {
        private readonly IAppDbContext _context = context;
        private readonly ILogger<DeleteCarriageCommandHandler> _logger = logger;

        public async Task<Result<Deleted>> Handle(DeleteCarriageCommand request, CancellationToken cancellationToken)
        {
            var carriage = await _context.Carriages
                .Include(x => x.Seats)
                .ThenInclude(x => x.Tickets)
                .FirstOrDefaultAsync(x => x.Id == request.CarriageID, cancellationToken);

            if (carriage is null)
            {
                _logger.LogWarning(
                    "Delete carriage aborted: Carriage '{CarriageId}' was not found.",
                    request.CarriageID);

                return CarriageErrors.CarriageNotFound;
            }


            if (await _context.Trips.AnyAsync(x => x.TrainId == carriage.TrainId && (x.Status == TripStatus.OnTheWay || x.Status == TripStatus.Scheduled)))
            {
                _logger.LogWarning(
                        "Delete carriage aborted: Carriage '{CarriageId}' belongs to Train '{TrainId}' which has an active or scheduled trip.",
                        carriage.Id,
                        carriage.TrainId);

                return Error.Conflict(
                    "Carriage.HasActiveOrScheduledTrip",
                    "Cannot delete this carriage because its train has an active or scheduled trip.");
            }


            var hasActiveTickets = carriage.Seats.Any(seat =>
                seat.Tickets.Any(ticket =>
                    !ticket.IsDelete &&
                    (ticket.Status == TicketStatus.Pending ||
                     ticket.Status == TicketStatus.Confirmed || ticket.Status == TicketStatus.Used)));

            if (hasActiveTickets)
            {
                _logger.LogWarning(
                    "Delete carriage aborted: Carriage '{CarriageId}' contains seats with active tickets.",
                    carriage.Id);

                return CarriageErrors.CarriageHasActiveTickets;
            }



            foreach (var seat in carriage.Seats)
            {
                seat.Delete();
            }

            var deleteCarriageResult = carriage.Delete();

            if(deleteCarriageResult.IsError)
            {
                return deleteCarriageResult.Errors;
            }

            await _context.SaveChangesAsync(cancellationToken);
            _logger.LogInformation("Carriage with id {CarriageId} deleted successfully.", carriage.Id);
            return Result.Deleted;

        }
    }



}

using Masar.Application.Common.Interfaces;
using Masar.Domain.Common.Results;
using Masar.Domain.Seats;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Masar.Application.Features.Seats.Commands.CreateSeats
{
    public sealed class CreateSeatsCommandHandler(
    IAppDbContext context,
    ILogger<CreateSeatsCommandHandler> logger)
    : IRequestHandler<CreateSeatsCommand, Result<Created>>
    {
        private readonly IAppDbContext _context = context;
        private readonly ILogger<CreateSeatsCommandHandler> _logger = logger;

        public async Task<Result<Created>> Handle(
            CreateSeatsCommand command,
            CancellationToken ct)
        {
            if (command.Seats is null || command.Seats.Count == 0)
            {
                _logger.LogWarning(
                    "Create seats aborted: No seats were provided.");

                return SeatErrors.EmptySeatsSelection;
            }

            var carriageExists = await _context.Carriages
                .AnyAsync(x => x.Id == command.CarriageId, ct);

            if (!carriageExists)
            {
                _logger.LogWarning(
                    "Create seats aborted: Carriage '{CarriageId}' was not found.",
                    command.CarriageId);

                return SeatErrors.CarriageNotFound;
            }

            var normalizedSeats = command.Seats
                .Select(x => new
                {
                    RowNumber = x.RowNumber.Trim(),
                    x.ColumnNumber
                })
                .ToList();

            var hasDuplicatePositions = normalizedSeats
                .GroupBy(x => new { x.RowNumber, x.ColumnNumber })
                .Any(g => g.Count() > 1);

            if (hasDuplicatePositions)
            {
                _logger.LogWarning(
                    "Create seats aborted: The request contains duplicate seat positions for Carriage '{CarriageId}'.",
                    command.CarriageId);

                return SeatErrors.DuplicateSeatPositions;
            }

            var requestedRows = normalizedSeats
                .Select(x => x.RowNumber)
                .Distinct()
                .ToList();

            var existingSeats = await _context.Seats
                .Where(x => x.CarriageId == command.CarriageId &&
                            requestedRows.Contains(x.RowNumber))
                .Select(x => new
                {
                    x.RowNumber,
                    x.ColumnNumber
                })
                .ToListAsync(ct);

            var hasExistingPositions = normalizedSeats.Any(requested =>
                existingSeats.Any(existing =>
                    existing.RowNumber == requested.RowNumber &&
                    existing.ColumnNumber == requested.ColumnNumber));

            if (hasExistingPositions)
            {
                _logger.LogWarning(
                    "Create seats aborted: One or more requested positions already exist in Carriage '{CarriageId}'.",
                    command.CarriageId);

                return SeatErrors.SeatPositionAlreadyExists;
            }

            var seatsToCreate = new List<Masar.Domain.Seats.Seat>();

            foreach (var seat in normalizedSeats)
            {
                var createSeatResult = Masar.Domain.Seats.Seat.Create(
                    Guid.NewGuid(),
                    command.CarriageId,
                    seat.RowNumber,
                    seat.ColumnNumber);

                if (createSeatResult.IsError)
                {
                    _logger.LogWarning(
                        "Create seats aborted: Domain validation failed for Row '{RowNumber}', Column '{ColumnNumber}' in Carriage '{CarriageId}'.",
                        seat.RowNumber,
                        seat.ColumnNumber,
                        command.CarriageId);

                    return createSeatResult.Errors;
                }

                seatsToCreate.Add(createSeatResult.Value);
            }

            await _context.Seats.AddRangeAsync(seatsToCreate, ct);

            await _context.SaveChangesAsync(ct);

            _logger.LogInformation(
                "Successfully created {SeatCount} seats in Carriage '{CarriageId}'.",
                seatsToCreate.Count,
                command.CarriageId);

            return Result.Created;
        }
    }


}

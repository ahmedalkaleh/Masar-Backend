using Masar.Application.Common.Interfaces;
using Masar.Application.Features.Carriages.Dtos; // عدّل حسب مسار DTO لديك
using Masar.Application.Features.Carriages.Mappers; // عدّل حسب مسار Mapper لديك
using Masar.Domain.Carriages;
using Masar.Domain.Common.Results;
using Masar.Domain.Seats;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Masar.Application.Features.Carriages.Commands.CreateCarriageWithSeats;

public sealed class CreateCarriageWithSeatsCommandHandler(
    IAppDbContext context,
    ILogger<CreateCarriageWithSeatsCommandHandler> logger)
    : IRequestHandler<CreateCarriageWithSeatsCommand, Result<CarriageDto>>
{
    private readonly IAppDbContext _context = context;
    private readonly ILogger<CreateCarriageWithSeatsCommandHandler> _logger = logger;

    public async Task<Result<CarriageDto>> Handle(
        CreateCarriageWithSeatsCommand command,
        CancellationToken cancellationToken)
    {
        var trainExists = await _context.Trains
            .AnyAsync(x => x.Id == command.TrainId && !x.IsDelete, cancellationToken);

        if (!trainExists)
        {
            _logger.LogWarning(
                "Carriage creation aborted. Train {TrainId} was not found.",
                command.TrainId);

            return Error.NotFound("Train_Not_Found", $"Train with ID {command.TrainId} was not found.");
        }

        var carriageNumberExists = await _context.Carriages
            .AnyAsync(
                x => x.TrainId == command.TrainId &&
                     x.CarriageNumber == command.CarriageNumber &&
                     !x.IsDelete,
                cancellationToken);

        if (carriageNumberExists)
        {
            _logger.LogWarning(
                "Carriage creation aborted. Carriage number {CarriageNumber} already exists in Train {TrainId}.",
                command.CarriageNumber,
                command.TrainId);

            return Error.Conflict(
                "Carriage_Number_Exists",
                $"Carriage number {command.CarriageNumber} already exists in this train.");
        }

        var seatsInput = command.Seats ?? [];
        var totalSeats = checked((short)seatsInput.Count);
        var carriageId = Guid.NewGuid();

        var carriageResult = Carriage.Create(
            carriageId,
            command.TrainId,
            command.CarriageNumber,
            totalSeats);

        if (carriageResult.IsError)
            return carriageResult.Errors;

        var carriage = carriageResult.Value;
        var seats = new List<Seat>(seatsInput.Count);

        foreach (var seatInput in seatsInput)
        {
            var seatResult = Seat.Create(
                Guid.NewGuid(),
                carriageId,
                seatInput.RowNumber.Trim(),
                seatInput.ColumnNumber,
                seatInput.SeatType);

            if (seatResult.IsError)
                return seatResult.Errors;

            seats.Add(seatResult.Value);
        }

        await _context.Carriages.AddAsync(carriage, cancellationToken);
        await _context.Seats.AddRangeAsync(seats, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);

        _logger.LogInformation(
            "Carriage {CarriageNumber} and its {SeatsCount} seats were created successfully for Train {TrainId}.",
            carriage.CarriageNumber,
            seats.Count,
            command.TrainId);

        return carriage.ToDto();
    }
}
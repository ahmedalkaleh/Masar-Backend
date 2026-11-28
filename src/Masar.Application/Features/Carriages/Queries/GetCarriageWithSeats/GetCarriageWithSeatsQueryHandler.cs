using Masar.Application.Common.Interfaces;
using Masar.Application.Features.Carriages.Dtos;
using Masar.Domain.Carriages;
using Masar.Domain.Common.Results;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Masar.Application.Features.Carriages.Queries.GetCarriageWithSeats;

public sealed class GetCarriageWithSeatsQueryHandler(
    IAppDbContext context,
    ILogger<GetCarriageWithSeatsQueryHandler> logger)
    : IRequestHandler<GetCarriageWithSeatsQuery, Result<CarriageWithSeatsDto>>
{
    private readonly IAppDbContext _context = context;
    private readonly ILogger<GetCarriageWithSeatsQueryHandler> _logger = logger;

    public async Task<Result<CarriageWithSeatsDto>> Handle(
        GetCarriageWithSeatsQuery query,
        CancellationToken cancellationToken)
    {
        if (query.CarriageId == Guid.Empty)
        {
            return Error.Validation("Carriage.Id.Required", "Carriage ID is required.");
        }

        var carriage = await _context.Carriages
            .AsNoTracking()
            .Where(c => c.Id == query.CarriageId && !c.IsDelete)
            .Select(c => new CarriageWithSeatsDto
            {
                CarriageId = c.Id,
                TrainId = c.TrainId,
                CarriageNumber = c.CarriageNumber,
                TotalSeats = c.TotalSeats,
                Seats = c.Seats
                    .Where(s => !s.IsDelete)
                    .OrderBy(s => s.RowNumber)
                    .ThenBy(s => s.ColumnNumber)
                    .Select(s => new SeatItemDto
                    {
                        SeatId = s.Id,
                        SeatNumber = s.SeatNumber,
                        RowNumber = s.RowNumber,
                        ColumnNumber = s.ColumnNumber,
                        SeatType = s.SeatType,
                        IsActive = s.IsActive
                    })
                    .ToList()
            })
            .FirstOrDefaultAsync(cancellationToken);

        if (carriage is null)
        {
            _logger.LogWarning("Carriage with ID {CarriageId} was not found.", query.CarriageId);
            return CarriageErrors.CarriageNotFound; // تأكد من اسم الخطأ في CarriageErrors أو استبدله بـ Error.NotFound
        }

        return carriage;
    }
}
using Masar.Application.Common.Interfaces;
using Masar.Application.Features.Trips.Dtos;
using Masar.Domain.Common.Results;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Masar.Application.Features.Trips.Queries.GetByTrainId;

public class GetTripsByTrainIdQueryHandler(
    IAppDbContext context,
    ILogger<GetTripsByTrainIdQueryHandler> logger)
    : IRequestHandler<GetTripsByTrainIdQuery, Result<List<TripDetailsDto>>>
{
    private readonly IAppDbContext _context = context;
    private readonly ILogger<GetTripsByTrainIdQueryHandler> _logger = logger;

    public async Task<Result<List<TripDetailsDto>>> Handle(
        GetTripsByTrainIdQuery query,
        CancellationToken cancellationToken)
    {
        if (query.TrainId == Guid.Empty)
        {
            _logger.LogWarning("Get trips by train aborted. TrainId is empty.");
            return Error.Validation("Train.Id.Required", "Train ID is required.");
        }

        var trips = await _context.Trips
            .AsNoTracking()
            .Where(x => x.TrainId == query.TrainId && !x.IsDelete)
            .OrderByDescending(x => x.DepartureTime)
            .Select(x => new TripDetailsDto
            {
                TripId = x.Id,
                OriginStationId = x.OriginStationId,
                OriginStationNameAr = x.OriginStation.NameAr,
                OriginStationNameEn = x.OriginStation.NameEn,
                DestinationStationId = x.DestinationStationId,
                DestinationStationNameAr = x.DestinationStation.NameAr,
                DestinationStationNameEn = x.DestinationStation.NameEn,
                DepartureTime = x.DepartureTime,
                Status = x.Status,
                EstimatedArrivalTime = x.EstimatedArrivalTime,
                TripStops = x.TripStops
                    .OrderBy(s => s.StopOrder)
                    .Select(s => new TripStopDetailsDto
                    {
                        TripStopId = s.Id,
                        StationId = s.StationId,
                        StationNameAr = s.Station.NameAr,
                        StationNameEn = s.Station.NameEn,
                        StopOrder = s.StopOrder,
                        ScheduledDeparture = s.ScheduledDeparture,
                        ScheduledArrival = s.ScheduledArrival,
                        DwellTimeMinutes = s.DwellTimeMinutes
                    }).ToList()
            })
            .ToListAsync(cancellationToken);

        return trips;
    }
}
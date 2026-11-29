using Masar.Application.Common.Interfaces;
using Masar.Application.Features.Trips.Dtos;
using Masar.Domain.Common.Results;
using Masar.Domain.Trips;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Masar.Application.Features.Trips.Queries.Search;

public class SearchTripsQueryHandler(
    IAppDbContext context,
    ILogger<SearchTripsQueryHandler> logger)
    : IRequestHandler<SearchTripsQuery, Result<List<TripSearchResultDto>>>
{
    private readonly IAppDbContext _context = context;
    private readonly ILogger<SearchTripsQueryHandler> _logger = logger;

    public async Task<Result<List<TripSearchResultDto>>> Handle(
        SearchTripsQuery query,
        CancellationToken cancellationToken)
    {
        if (query.FromStationId == Guid.Empty || query.ToStationId == Guid.Empty)
        {
            _logger.LogWarning("Trip search aborted. FromStationId or ToStationId is empty.");
            return Error.Validation("TripSearch.Stations.Required", "Origin and destination stations are required.");
        }

        if (query.FromStationId == query.ToStationId)
        {
            _logger.LogWarning("Trip search aborted. FromStationId equals ToStationId ({StationId}).", query.FromStationId);
            return Error.Validation("TripSearch.SameStation", "Origin and destination stations must be different.");
        }

        // تحديد بداية ونهاية اليوم المطلوب بصيغة UTC
        var dayStartUtc = DateTime.SpecifyKind(query.TravelDate.ToDateTime(TimeOnly.MinValue), DateTimeKind.Utc);
        var dayEndUtc = dayStartUtc.AddDays(1);

        // جلب الرحلات غير المحذوفة وغير الملغاة مع محطاتها ومحطاتها المرتبطة
        var candidateTrips = await _context.Trips
            .AsNoTracking()
            .Include(t => t.OriginStation)
            .Include(t => t.DestinationStation)
            .Include(t => t.TripStops)
                .ThenInclude(s => s.Station)
            .Where(t =>
                !t.IsDelete &&
                t.Status != TripStatus.Cancelled)
            .ToListAsync(cancellationToken);

        var matchingTrips = new List<TripSearchResultDto>();

        foreach (var trip in candidateTrips)
        {
            // بناء نقاط المسار بالترتيب من البداية حتى النهاية
            var routePoints = BuildOrderedRoutePoints(trip);

            int fromIndex = routePoints.FindIndex(p => p.StationId == query.FromStationId);
            int toIndex = routePoints.FindIndex(p => p.StationId == query.ToStationId);

            // يجب أن تمر الرحلة بالمحطتين ويكون ترتيب الوصول بعد الانطلاق
            if (fromIndex == -1 || toIndex == -1 || fromIndex >= toIndex)
                continue;

            var fromPoint = routePoints[fromIndex];
            var toPoint = routePoints[toIndex];

            // التحقق من أن المغادرة من محطة الانطلاق المختارة تقع ضمن اليوم المطلوب
            if (fromPoint.DepartureTime < dayStartUtc || fromPoint.DepartureTime >= dayEndUtc)
                continue;

            matchingTrips.Add(new TripSearchResultDto
            {
                TripId = trip.Id,
                TrainId = trip.TrainId,
                Status = trip.Status,
                FromStationId = fromPoint.StationId,
                FromStationNameAr = fromPoint.StationNameAr,
                FromStationNameEn = fromPoint.StationNameEn,
                DepartureFromSelectedStation = fromPoint.DepartureTime,
                ToStationId = toPoint.StationId,
                ToStationNameAr = toPoint.StationNameAr,
                ToStationNameEn = toPoint.StationNameEn,
                ArrivalAtSelectedStation = toPoint.ArrivalTime,
                TripOriginStationId = trip.OriginStationId,
                TripDestinationStationId = trip.DestinationStationId,
                TripDepartureTime = trip.DepartureTime,
                TripEstimatedArrivalTime = trip.EstimatedArrivalTime
            });
        }

        // ترتيب النتائج حسب موعد المغادرة من محطة الانطلاق المختارة
        var orderedResults = matchingTrips
            .OrderBy(r => r.DepartureFromSelectedStation)
            .ToList();

        return orderedResults;
    }

    private static List<RoutePoint> BuildOrderedRoutePoints(Trip trip)
    {
        var points = new List<RoutePoint>
        {
            new(
                trip.OriginStationId,
                trip.OriginStation?.NameAr ?? string.Empty,
                trip.OriginStation?.NameEn ?? string.Empty,
                trip.DepartureTime,
                trip.DepartureTime)
        };

        foreach (var stop in trip.TripStops.OrderBy(s => s.StopOrder))
        {
            var departureAtStop = stop.ScheduledDeparture != default
                ? stop.ScheduledDeparture
                : stop.ScheduledArrival.AddMinutes(stop.DwellTimeMinutes);

            points.Add(new(
                stop.StationId,
                stop.Station?.NameAr ?? string.Empty,
                stop.Station?.NameEn ?? string.Empty,
                stop.ScheduledArrival,
                departureAtStop));
        }

        points.Add(new(
            trip.DestinationStationId,
            trip.DestinationStation?.NameAr ?? string.Empty,
            trip.DestinationStation?.NameEn ?? string.Empty,
            trip.EstimatedArrivalTime,
            trip.EstimatedArrivalTime));

        return points;
    }

    private sealed record RoutePoint(
        Guid StationId,
        string StationNameAr,
        string StationNameEn,
        DateTime ArrivalTime,
        DateTime DepartureTime);
}
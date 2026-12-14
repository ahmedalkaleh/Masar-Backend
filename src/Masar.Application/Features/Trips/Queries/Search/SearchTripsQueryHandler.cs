
using Masar.Application.Common.Interfaces;
using Masar.Application.Features.Trips.Dtos;
using Masar.Domain.Common.Results;
using Masar.Domain.RouteTemplateStops;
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
        if (query.FromStationId == Guid.Empty ||
            query.ToStationId == Guid.Empty)
        {
            _logger.LogWarning(
                "Trip search aborted. FromStationId or ToStationId is empty.");

            return Error.Validation(
                "TripSearch.Stations.Required",
                "Origin and destination stations are required.");
        }

        if (query.FromStationId == query.ToStationId)
        {
            _logger.LogWarning(
                "Trip search aborted. FromStationId equals ToStationId ({StationId}).",
                query.FromStationId);

            return Error.Validation(
                "TripSearch.SameStation",
                "Origin and destination stations must be different.");
        }

        var dayStartUtc = DateTime.SpecifyKind(
            query.TravelDate.ToDateTime(TimeOnly.MinValue),
            DateTimeKind.Utc);

        var dayEndUtc = dayStartUtc.AddDays(1);

        var candidateTrips = await _context.Trips
            .AsNoTracking()
            .Include(t => t.OriginStation)
            .Include(t => t.DestinationStation)
            .Include(t => t.TripStops.Where(s => !s.IsDelete))
                .ThenInclude(s => s.Station)
            .Where(t =>
                !t.IsDelete &&
                t.Status != TripStatus.Cancelled)
            .ToListAsync(cancellationToken);

        var matchingTrips = new List<TripSearchResultDto>();

        const decimal priceOf1Km = 1000m;

        foreach (var trip in candidateTrips)
        {
            var routePoints = BuildOrderedRoutePoints(trip);

            var fromIndex = routePoints.FindIndex(
                p => p.StationId == query.FromStationId);

            var toIndex = routePoints.FindIndex(
                p => p.StationId == query.ToStationId);

            if (fromIndex == -1 ||
                toIndex == -1 ||
                fromIndex >= toIndex)
            {
                continue;
            }

            var fromPoint = routePoints[fromIndex];
            var toPoint = routePoints[toIndex];

            if (fromPoint.DepartureTime < dayStartUtc ||
                fromPoint.DepartureTime >= dayEndUtc)
            {
                continue;
            }

            // Calculate ticket price for the selected route segment.
            var orderedStationIds = routePoints
                .Select(p => p.StationId)
                .ToList();

            var routeSegments = await _context.RouteSegments
                .AsNoTracking()
                .Where(x =>
                    orderedStationIds.Contains(x.FirstStationId) &&
                    orderedStationIds.Contains(x.SecondStationId))
                .ToListAsync(cancellationToken);

            decimal pricePerTicket = 0m;

            for (var i = fromIndex; i < toIndex; i++)
            {
                var fromStationId = routePoints[i].StationId;
                var toStationId = routePoints[i + 1].StationId;

                var segment = routeSegments.FirstOrDefault(x =>
                    (x.FirstStationId == fromStationId &&
                     x.SecondStationId == toStationId) ||
                    (x.FirstStationId == toStationId &&
                     x.SecondStationId == fromStationId));

                if (segment is null)
                {
                    _logger.LogWarning(
                        "Route segment not found between {FromStationId} and {ToStationId} for Trip {TripId}.",
                        fromStationId,
                        toStationId,
                        trip.Id);

                    return RouteTemplateStopErrors.RouteSegmentNotFound;
                }

                pricePerTicket += segment.DistanceKm * priceOf1Km;
            }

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
                TripEstimatedArrivalTime = trip.EstimatedArrivalTime,

                PricePerTicket = pricePerTicket
            });
        }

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

        foreach (var stop in trip.TripStops
                     .Where(s => !s.IsDelete)
                     .OrderBy(s => s.StopOrder))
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

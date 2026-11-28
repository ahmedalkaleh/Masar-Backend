using Masar.Application.Features.Trips.Dtos;
using Masar.Domain.Common.Results;
using MediatR;

namespace Masar.Application.Features.Trips.Queries.Search;

public sealed record SearchTripsQuery(
    Guid FromStationId,
    Guid ToStationId,
    DateOnly TravelDate) : IRequest<Result<List<TripSearchResultDto>>>;
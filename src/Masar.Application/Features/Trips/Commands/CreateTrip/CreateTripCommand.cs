using Masar.Application.Features.Trips.Dtos;
using Masar.Domain.Common.Results;
using MediatR;

namespace Masar.Application.Features.Trips.Commands.CreateTrip;

public record CreateTripCommand : IRequest<Result<TripDto>>
{
    /// <summary>
    /// The train assigned to the trip.
    /// </summary>
    public Guid TrainId { get; init; }

    /// <summary>
    /// The route template used for the trip.
    /// </summary>
    public Guid RoutTemplateId { get; init; }

    /// <summary>
    /// The scheduled departure date and time of the trip.
    /// Must be later than the current date and time.
    /// </summary>
    public DateTime DepartureTime { get; init; }

    /// <summary>
    /// Dwell times in minutes for intermediate stops,
    /// ordered by StopOrder in the route template.
    /// </summary>
    public IReadOnlyList<int> DwellTimes { get; init; } = Array.Empty<int>();
}
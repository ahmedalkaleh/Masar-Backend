using Masar.Application.Features.Trips.Dtos;
using Masar.Domain.Common.Results;
using MediatR;

namespace Masar.Application.Features.Trips.Commands.RescheduleTrip;

public sealed record RescheduleTripCommand(
    Guid TripId,
    DateTime NewDepartureTime) : IRequest<Result<TripDto>>;
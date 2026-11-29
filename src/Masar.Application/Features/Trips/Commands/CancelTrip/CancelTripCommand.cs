using Masar.Domain.Common.Results;
using MediatR;

namespace Masar.Application.Features.Trips.Commands.CancelTrip;

public sealed record CancelTripCommand(Guid TripId) : IRequest<Result<Updated>>;
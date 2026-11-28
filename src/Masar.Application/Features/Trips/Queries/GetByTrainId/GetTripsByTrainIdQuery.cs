using Masar.Application.Features.Trips.Dtos;
using Masar.Domain.Common.Results;
using MediatR;

namespace Masar.Application.Features.Trips.Queries.GetByTrainId;

public sealed record GetTripsByTrainIdQuery(Guid TrainId) : IRequest<Result<List<TripDetailsDto>>>;
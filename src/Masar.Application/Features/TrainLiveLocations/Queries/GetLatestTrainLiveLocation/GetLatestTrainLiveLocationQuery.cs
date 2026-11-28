using Masar.Domain.Common.Results;
using MediatR;

namespace Masar.Application.Features.TrainLiveLocations.Queries
    .GetLatestTrainLiveLocation;

public sealed record GetLatestTrainLiveLocationQuery(
    Guid TripId
) : IRequest<Result<TrainLiveLocationResponse>>;
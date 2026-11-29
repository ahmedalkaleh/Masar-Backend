
using Masar.Domain.Common.Results;
using MediatR;

namespace Masar.Application.Features.TrainLiveLocations.Commands.UpdateTrainLiveLocation;

public sealed record UpdateTrainLiveLocationCommand(
    Guid TripId,
    Guid? CurrentSegmentId,
    decimal Latitude,
    decimal Longitude,
    decimal SpeedKmh,
    int DelayMinutes
) : IRequest<Result<Updated>>;

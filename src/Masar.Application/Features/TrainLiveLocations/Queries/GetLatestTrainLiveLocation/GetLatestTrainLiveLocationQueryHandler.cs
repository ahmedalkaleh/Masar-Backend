using Masar.Application.Common.Interfaces;
using Masar.Domain.Common.Results;
using Masar.Domain.TrainLiveLocations;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Masar.Application.Features.TrainLiveLocations.Queries
    .GetLatestTrainLiveLocation;

public sealed class GetLatestTrainLiveLocationQueryHandler(
    IAppDbContext context
) : IRequestHandler<
    GetLatestTrainLiveLocationQuery,
    Result<TrainLiveLocationResponse>>
{
    public async Task<Result<TrainLiveLocationResponse>> Handle(
        GetLatestTrainLiveLocationQuery request,
        CancellationToken cancellationToken)
    {
        var tripExists = await context.Trips
            .AnyAsync(
                x => x.Id == request.TripId,
                cancellationToken);

        if (!tripExists)
            return TrainLiveLocationErrors.TripNotFound;

        var latestLocation = await context.TrainLiveLocations
            .AsNoTracking()
            .Where(x =>
                x.TripId == request.TripId &&
                !x.IsDelete)
            .OrderByDescending(x => x.LastUpdatedUtcdatetime2)
            .Select(x => new TrainLiveLocationResponse(
                x.TripId,
                x.CurrentSegmentId,
                x.ProgressPercentage,
                x.CurrentLatitude,
                x.CurrentLongitude,
                x.CurrentSpeedKmh,
                x.DelayMinutes,
                x.LastUpdatedUtcdatetime2))
            .FirstOrDefaultAsync(cancellationToken);

        if (latestLocation is null)
            return TrainLiveLocationErrors.LocationNotFound;

        return latestLocation;
    }
}
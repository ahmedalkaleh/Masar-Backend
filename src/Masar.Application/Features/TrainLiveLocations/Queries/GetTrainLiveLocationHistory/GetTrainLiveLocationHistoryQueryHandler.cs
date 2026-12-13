using Masar.Application.Common.Interfaces;
using Masar.Domain.Common.Results;
using Masar.Domain.TrainLiveLocations;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Masar.Application.Features.TrainLiveLocations.Queries
    .GetTrainLiveLocationHistory;

public sealed class GetTrainLiveLocationHistoryQueryHandler(
    IAppDbContext context
) : IRequestHandler<
    GetTrainLiveLocationHistoryQuery,
    Result<TrainLiveLocationHistoryResponse>>
{
    public async Task<Result<TrainLiveLocationHistoryResponse>> Handle(
        GetTrainLiveLocationHistoryQuery request,
        CancellationToken cancellationToken)
    {
        var tripExists = await context.Trips
            .AnyAsync(
                x => x.Id == request.TripId,
                cancellationToken);

        if (!tripExists)
            return TrainLiveLocationErrors.TripNotFound;

        var query = context.TrainLiveLocations
            .AsNoTracking()
            .Where(x => x.TripId == request.TripId);

        if (request.FromDate.HasValue)
        {
            query = query.Where(
                x => x.LastUpdatedUtcdatetime2 >= request.FromDate.Value);
        }

        if (request.ToDate.HasValue)
        {
            query = query.Where(
                x => x.LastUpdatedUtcdatetime2 <= request.ToDate.Value);
        }

        var totalCount = await query.CountAsync(cancellationToken);

        var items = await query
            .OrderByDescending(x => x.LastUpdatedUtcdatetime2)
            .ThenByDescending(x => x.Id)
            .Skip((request.PageNumber - 1) * request.PageSize)
            .Take(request.PageSize)
            .Select(x => new TrainLiveLocationHistoryItem(
                x.Id,
                x.TripId,
                x.CurrentSegmentId,
                x.ProgressPercentage,
                x.CurrentLatitude,
                x.CurrentLongitude,
                x.CurrentSpeedKmh,
                x.DelayMinutes,
                x.LastUpdatedUtcdatetime2))
            .ToListAsync(cancellationToken);

        var totalPages = (int)Math.Ceiling(
            totalCount / (double)request.PageSize);

        var response = new TrainLiveLocationHistoryResponse(
            items,
            request.PageNumber,
            request.PageSize,
            totalCount,
            totalPages,
            request.PageNumber > 1,
            request.PageNumber < totalPages
        );

        return response;
    }
}
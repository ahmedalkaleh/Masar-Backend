using Masar.Domain.Common.Results;
using MediatR;

namespace Masar.Application.Features.TrainLiveLocations.Queries
    .GetTrainLiveLocationHistory;

public sealed record GetTrainLiveLocationHistoryQuery(
    Guid TripId,
    int PageNumber = 1,
    int PageSize = 20,
    DateTime? FromDate = null,
    DateTime? ToDate = null
) : IRequest<Result<TrainLiveLocationHistoryResponse>>;
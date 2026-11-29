using Masar.Application.Features.TrainLiveLocations;

namespace Masar.Application.Common.Interfaces;

public interface ITrainLiveLocationNotifier
{
    Task NotifyLocationUpdatedAsync(
        LiveLocationUpdateMessage message,
        CancellationToken cancellationToken = default);
}
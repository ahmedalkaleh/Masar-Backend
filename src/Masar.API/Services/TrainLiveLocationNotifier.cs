using Masar.API.Hubs;
using Masar.Application.Common.Interfaces;
using Masar.Application.Features.TrainLiveLocations;
using Microsoft.AspNetCore.SignalR;

namespace Masar.API.Services;

public sealed class TrainLiveLocationNotifier(
    IHubContext<TrainLiveLocationHub> hubContext)
    : ITrainLiveLocationNotifier
{
    public Task NotifyLocationUpdatedAsync(
        LiveLocationUpdateMessage message,
        CancellationToken cancellationToken = default)
    {
        return hubContext.Clients
            .Group(TrainLiveLocationHub.GetTripGroupName(message.TripId))
            .SendAsync(
                "LocationUpdated",
                message,
                cancellationToken);
    }
}
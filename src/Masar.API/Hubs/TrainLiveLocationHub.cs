using Microsoft.AspNetCore.SignalR;

namespace Masar.API.Hubs;

public sealed class TrainLiveLocationHub : Hub
{
    public static string GetTripGroupName(Guid tripId)
        => $"trip-{tripId}";

    public async Task JoinTrip(Guid tripId)
    {
        if (tripId == Guid.Empty)
            throw new HubException("Invalid Trip ID.");

        await Groups.AddToGroupAsync(
            Context.ConnectionId,
            GetTripGroupName(tripId));
    }

    public async Task LeaveTrip(Guid tripId)
    {
        if (tripId == Guid.Empty)
            throw new HubException("Invalid Trip ID.");

        await Groups.RemoveFromGroupAsync(
            Context.ConnectionId,
            GetTripGroupName(tripId));
    }
}
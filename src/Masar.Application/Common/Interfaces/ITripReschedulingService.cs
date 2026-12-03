
using Masar.Domain.Common.Results;
using Masar.Domain.Trips;

namespace Masar.Application.Common.Interfaces;


public enum TrainTripOperation
{
    Reschedule,
    Start
}

public interface ITripReschedulingService
{
    Task<Error?> RescheduleAsync(
        Trip trip,
        DateTime newDepartureTime,
        TrainTripOperation operation,
        CancellationToken ct);
}

using Masar.Domain.Bookings;
using Masar.Domain.Common;
using Masar.Domain.Common.Results;
using Masar.Domain.RouteSegments;
using Masar.Domain.Seats;
using Masar.Domain.Stations;
using Masar.Domain.TrainLiveLocations;
using Masar.Domain.Trains;
using Masar.Domain.TripStops;
using System;
using System.Collections.Generic;
using System.Xml.Linq;

namespace Masar.Domain.Trips;

public partial class Trip : AuditableEntity
{

    public Guid TrainId { get; private set; }

    public Guid OriginStationId { get; private set; }

    public Guid DestinationStationId { get; private set; }

    public DateTime DepartureTime { get; private set; }

    public DateTime EstimatedArrivalTime { get; private set; }

    public DateTime? ActualArrivalTime { get; private set; }

    public TripStatus Status { get;  set; }

    public bool IsDelete { get; private set; }

    public virtual ICollection<Booking> Bookings { get; private set; } = new List<Booking>();
     
    public virtual Station DestinationStation { get; private set; } = null!;

    public virtual Station OriginStation { get; private set; } = null!;

    public virtual Train Train { get; private set; } = null!;

    public virtual ICollection<TrainLiveLocation> TrainLiveLocations { get; private set; } = new List<TrainLiveLocation>();

    public virtual ICollection<TripStop> TripStops { get; private set; } = new List<TripStop>();

    private readonly List<TripStaffAssignment> _staffAssignments = [];
    public IReadOnlyCollection<TripStaffAssignment> StaffAssignments => _staffAssignments.AsReadOnly();

    public Result<Updated> AssignStaff(Guid staffUserId, DateTime utcNow)
    {
        if (staffUserId == Guid.Empty)
            return Error.Validation("Trip.StaffUserId.Required", "Staff user ID is required.");

        var existing = _staffAssignments.FirstOrDefault(x => x.StaffUserId == staffUserId);
        if (existing is not null)
        {
            if (!existing.IsActive)
                existing.Activate();

            return Result.Updated;
        }
        
        _staffAssignments.Add(TripStaffAssignment.Create(Id, staffUserId, utcNow));
        return Result.Updated;
    }

    public Result<Updated> UnassignStaff(Guid staffUserId)
    {
        var existing = _staffAssignments.FirstOrDefault(x => x.StaffUserId == staffUserId && x.IsActive);
        if (existing is null)
            return Error.NotFound("Trip.StaffAssignment.NotFound", "Staff assignment not found for this trip.");

        existing.Deactivate();
        return Result.Updated;
    }

    public bool IsStaffAssigned(Guid? userId)
    {
        if (userId == Guid.Empty)
            return false;

        return _staffAssignments.Any(x => x.StaffUserId == userId && x.IsActive);
    }
    private Trip() { }


    private Trip(
    Guid id,
    Guid trainId,
    Guid originStationId,
    Guid destinationStationId,
    DateTime departureTime,
    DateTime estimatedArrivalTime,
    List<TripStop>? tripStops)
        :base(id)
    {
        TrainId = trainId;
        OriginStationId = originStationId;
        DestinationStationId = destinationStationId;
        DepartureTime = departureTime;
        EstimatedArrivalTime = estimatedArrivalTime;
        ActualArrivalTime = null;
        Status = TripStatus.Scheduled;
        TripStops = tripStops;

        IsDelete = false;
    }


    public static Result<Trip> Create(
    Guid id,
    Guid trainId,
    Guid originStationId,
    Guid destinationStationId,
    DateTime departureTime,
    DateTime estimatedArrivalTime,
    List<TripStop>? tripStops)
    {
        if (trainId == Guid.Empty)
        {
            return TripErrors.TrainIdRequired;
        }

        if (originStationId == Guid.Empty)
        {
            return TripErrors.OriginStationIdRequired;
        }

        if (destinationStationId == Guid.Empty)
        {
            return TripErrors.DestinationStationIdRequired;
        }

        if(originStationId == destinationStationId)
        {
            return TripErrors.SameOriginAndDestination;
        }

        if (departureTime < DateTime.UtcNow)
        {
            return TripErrors.DepartureTimeInPast;
        }

        if (estimatedArrivalTime <= departureTime)
        {
            return TripErrors.EstimatedArrivalBeforeDeparture;
        }

        return new Trip(id, trainId, originStationId, destinationStationId, departureTime, estimatedArrivalTime, tripStops);
    }


    public Result<Updated> Update(Guid trainId,Guid originStationId,Guid destinationStationId,
    DateTime departureTime,DateTime estimatedArrivalTime,TripStatus status,DateTime? actualArrivalTime)
    {
        if (trainId == Guid.Empty)
        {
            return TripErrors.TrainIdRequired;
        }

        if (originStationId == Guid.Empty)
        {
            return TripErrors.OriginStationIdRequired;
        }

        if (destinationStationId == Guid.Empty)
        {
            return TripErrors.DestinationStationIdRequired;
        }

        if (originStationId == destinationStationId)
        {
            return TripErrors.SameOriginAndDestination;
        }

        if (departureTime < DateTime.UtcNow)
        {
            return TripErrors.DepartureTimeInPast;
        }

        if (estimatedArrivalTime <= departureTime)
        {
            return TripErrors.EstimatedArrivalBeforeDeparture;
        }

        if (!Enum.IsDefined(typeof(TripStatus), status))
        {
            return TripErrors.InvalidStatus;
        }

        if(actualArrivalTime <= departureTime)
        {
            return TripErrors.ActualArrivalBeforeDeparture;
        }

        if(actualArrivalTime > DateTime.UtcNow)
        {
            return TripErrors.ActualArrivalTimeInFuture;
        }

        if(actualArrivalTime != null && status != TripStatus.Completed)
        {
            return TripErrors.ActualArrivalTimeNotAllowedForStatus;
        }
        

        TrainId = trainId;
        OriginStationId = originStationId;
        DestinationStationId = destinationStationId;
        DepartureTime = departureTime;
        EstimatedArrivalTime = estimatedArrivalTime;
        Status = status;
        ActualArrivalTime = actualArrivalTime;

        return Result.Updated;
    }


    public Result<Updated> Reschedule(
    DateTime newDepartureTime,
    DateTime newEstimatedArrivalTime,
    IReadOnlyList<(Guid StopId, DateTime ScheduledArrival, int DwellTimeMinutes)> updatedStops)
    {
        if (Status == TripStatus.Completed || Status == TripStatus.Cancelled || IsDelete)
        {
            return Error.Conflict("Trip.CannotReschedule", "Completed, cancelled, or deleted trips cannot be rescheduled.");
        }

        DateTime currentTime = DateTime.UtcNow;

        DateTime departureTime = new(
            newDepartureTime.Year,
            newDepartureTime.Month,
            newDepartureTime.Day,
            newDepartureTime.Hour,
            newDepartureTime.Minute,
            0);

        DateTime currentTimeWithoutSeconds = new(
            currentTime.Year,
            currentTime.Month,
            currentTime.Day,
            currentTime.Hour,
            currentTime.Minute,
            0);

        if (departureTime < currentTimeWithoutSeconds)
        {
            return TripErrors.DepartureTimeInPast;
        }

        if (newEstimatedArrivalTime <= newDepartureTime)
        {
            return TripErrors.EstimatedArrivalBeforeDeparture;
        }

        foreach (var stopUpdate in updatedStops)
        {
            var stop = TripStops.FirstOrDefault(s => s.Id == stopUpdate.StopId);
            if (stop is not null)
            {
                stop.Reschedule(stopUpdate.ScheduledArrival, stopUpdate.DwellTimeMinutes);
            }
        }

        DepartureTime = newDepartureTime;
        EstimatedArrivalTime = newEstimatedArrivalTime;
        return Result.Updated;
    }


    public Result<Updated> Start()
    {
        Status = TripStatus.OnTheWay;

        return Result.Updated;
    }

    public Result<Updated> Complete()
    {
        Status = TripStatus.Completed;
        ActualArrivalTime = DateTime.UtcNow;

        return Result.Updated;
    }

    public Result<Updated> Cancel()
    {
        Status = TripStatus.Cancelled;

        return Result.Updated;
    }

}

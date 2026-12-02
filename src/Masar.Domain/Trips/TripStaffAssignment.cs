using Masar.Domain.Common;
using Masar.Domain.Users;

namespace Masar.Domain.Trips;

public sealed class TripStaffAssignment : AuditableEntity
{
    public Guid TripId { get; private set; }
    public Guid StaffUserId { get; private set; }
    public DateTime AssignedAtUtc { get; private set; }
    public bool IsActive { get; private set; }

    public Trip Trip { get; private set; } = null!;
    public User StaffUser { get; private set; } = null!;

    private TripStaffAssignment() { }

    private TripStaffAssignment(Guid id, Guid tripId, Guid staffUserId, DateTime assignedAtUtc)
        : base(id)
    {
        TripId = tripId;
        StaffUserId = staffUserId;
        AssignedAtUtc = assignedAtUtc;
        IsActive = true;
    }

    public static TripStaffAssignment Create(Guid tripId, Guid staffUserId, DateTime assignedAtUtc)
    {
        return new TripStaffAssignment(Guid.NewGuid(), tripId, staffUserId, assignedAtUtc);
    }

    public void Deactivate() => IsActive = false;

    public void Activate() => IsActive = true;
}
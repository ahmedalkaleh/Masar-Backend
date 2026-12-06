using Masar.Domain.Bookings;
using Masar.Domain.Common;
using Masar.Domain.Common.Results;
using Masar.Domain.Identity;
using Masar.Domain.Persons;
using Masar.Domain.Trips;
using Masar.Domain.TripStops;
using System;
using System.Collections.Generic;
using System.Net.NetworkInformation;

namespace Masar.Domain.Users;

public partial class User : AuditableEntity
{

    public Guid PersonId { get; set; }

    public string Username { get; set; } = null!;

    public bool IsDelete { get; set; }

    public UserStatus Status { get; set; }

    public virtual Person Person { get; set; } = null!;

    public virtual Role Role { get; set; }

    public virtual ICollection<Booking> Bookings { get; private set; } = new List<Booking>();
    public virtual ICollection<TripStaffAssignment> TripStaffAssignments { get; private set; } = new List<TripStaffAssignment>();

    private User() { }

    private User(
    Guid id,
    string username,
    Role role,
    Person person)
        :base(id)
    {
        Username = username;
        Role = role;
        IsDelete = false;

        Status = UserStatus.Active;

        Person = person;
    }
    public static Result<User> Create(Guid id, string username, Role role, Person person)
    {
        if (id == Guid.Empty)
        {
            return UserError.UserNotFound;
        }

        if (string.IsNullOrWhiteSpace(username))
        {
            return UserError.UsernameRequired;
        }

        if (!Enum.IsDefined(typeof(Role), role))
        {
            return UserError.InvalidUserRole;
        }

        return new User(id, username, role, person);
    }
    public  Result<Updated> Update(Guid personId, string username, Role role)
    {
        if (personId == Guid.Empty)
        {
            return UserError.PersonIdRequired;
        }
        if (string.IsNullOrWhiteSpace(username))
        {
            return UserError.UsernameRequired;
        }

        if (!Enum.IsDefined(typeof(Role), role))
        {
            return UserError.InvalidUserRole;
        }

        return Result.Updated;
    }


    public Result<Updated> Update(UserStatus status)
    {

        if (!Enum.IsDefined(typeof(UserStatus), status))
        {
            return UserError.InvalidUserStatus;
        }

        this.Status = status;

        return Result.Updated;
    }


    public Result<Deleted> Delete()
    {
        IsDelete = true;

        return Result.Deleted;
    }

}

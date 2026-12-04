using Masar.Domain.Bookings;
using Masar.Domain.Common;
using Masar.Domain.Common.Results;
using Masar.Domain.Identity;
using Masar.Domain.Persons;
using Masar.Domain.TripStops;
using System;
using System.Collections.Generic;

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

    private User() { }

    private User(
    Guid id,
    Guid personId,
    string username,
    Role role)
        :base(id)
    {
        PersonId = personId;
        Username = username;
        Role = role;
        IsDelete = false;

        Status = UserStatus.Active;
    }
    public static Result<User> Create(Guid id, Guid personId, string username, Role role)
    {
        if (id == Guid.Empty)
        {
            return UserError.UserNotFound;
        }
        if (personId == Guid.Empty)
        {
            return UserError.PersonIdRequired;
        }
        if (string.IsNullOrWhiteSpace(username))
        {
            return UserError.UsernameRequired;
        }
        return new User(id, personId, username, role);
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

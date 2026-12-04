using Masar.Domain.Users;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;

namespace Masar.Infrastructure.Identity;

public class AppUser : IdentityUser
{
    public UserStatus Status { get; set; } = UserStatus.Active;
}
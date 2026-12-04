using Masar.Domain.Identity;
using Masar.Domain.Users;
using System;
using System.Collections.Generic;
using System.Text;

namespace Masar.Application.Features.Users.Dtos
{
    public class UserSummaryDto
    {
        public Guid UserId { get; set; }
        public string Username { get; set; } = string.Empty;
        public Role Role { get; set; }
        public UserStatus Status { get; set; }
    }
}

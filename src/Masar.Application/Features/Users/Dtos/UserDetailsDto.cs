using Masar.Domain.Identity;
using Masar.Domain.Users;

namespace Masar.Application.Features.Users.Dtos
{
    public class UserDetailsDto
    {
        public Guid UserId { get; set; }
        public string Username { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string PhoneNumber { get; set; } = string.Empty;
        public Role Role { get; set; }
        public UserStatus Status { get; set; }
    }
}

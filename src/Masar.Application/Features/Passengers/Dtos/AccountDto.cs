using System;
using System.Collections.Generic;
using System.Text;

namespace Masar.Application.Features.Passengers.Dtos
{
    public class AccountDto
    {
        public Guid UserId { get; set; }
        public string Username { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string PhoneNumber { get; set; } = string.Empty;
    }
}

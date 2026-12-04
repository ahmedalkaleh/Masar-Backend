using Masar.Domain.Common.Results;
using Masar.Domain.Trains;
using Masar.Domain.Users;
using MediatR;
using System;
using System.Collections.Generic;
using System.Text;

namespace Masar.Application.Features.Users.Commands.ChangeUserStatus
{
    public sealed record ChangeUserStatusCommand : IRequest<Result<Updated>>
    {
        /// <summary>
        /// The User to be change Status.
        /// </summary>
        public Guid UserID { get; init; }

        /// <summary>
        /// The Status of the user.
        /// 0 = Active, 1 = Inactive.
        /// </summary>
        public UserStatus Status { get; init; }
    }
}

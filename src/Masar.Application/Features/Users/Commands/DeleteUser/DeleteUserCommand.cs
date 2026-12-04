using Masar.Application.Features.Users.Commands.ChangeUserStatus;
using Masar.Domain.Common.Results;
using Masar.Domain.Trains;
using MediatR;
using System;
using System.Collections.Generic;
using System.Text;

namespace Masar.Application.Features.Users.Commands.DeleteUser
{
    public sealed record DeleteUserCommand(Guid UserID) : IRequest<Result<Deleted>>;
}

using Masar.Application.Features.Users.Dtos;
using Masar.Application.Features.Users.Queries.GetAll;
using Masar.Domain.Common.Results;
using MediatR;
using System;
using System.Collections.Generic;
using System.Text;
using static Microsoft.EntityFrameworkCore.DbLoggerCategory.Database;

namespace Masar.Application.Features.Users.Queries.GetById
{
    public sealed record GetUserByIdQuery(Guid UserID) : IRequest<Result<UserDetailsDto>>;
}

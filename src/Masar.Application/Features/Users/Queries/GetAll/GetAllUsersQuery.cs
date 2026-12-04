using Masar.Application.Features.Users.Dtos;
using Masar.Domain.Common.Results;
using MediatR;
using System;
using System.Collections.Generic;
using System.Text;

namespace Masar.Application.Features.Users.Queries.GetAll
{
    public sealed record GetAllUsersQuery : IRequest<Result<List<UserSummaryDto>>>;
}

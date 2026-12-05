using Masar.Application.Features.Passengers.Dtos;
using Masar.Application.Features.Users.Dtos;
using Masar.Domain.Common.Results;
using Masar.Domain.Users;
using MediatR;
using System;
using System.Collections.Generic;
using System.Text;

namespace Masar.Application.Features.Passengers.Queries.GetMyPassengerAccount
{
    public sealed record GetMyPassengerAccountQuery : IRequest<Result<PassengerAccountDto>>;

}
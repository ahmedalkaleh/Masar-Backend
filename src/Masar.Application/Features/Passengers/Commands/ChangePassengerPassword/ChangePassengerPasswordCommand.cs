using Masar.Application.Features.Passengers.Dtos;
using Masar.Application.Features.Passengers.Queries.GetMyPassengerAccount;
using Masar.Domain.Common.Results;
using MediatR;
using System;
using System.Collections.Generic;
using System.Text;

namespace Masar.Application.Features.Passengers.Commands.ChangePassengerPassword
{
    public sealed record ChangePassengerPasswordCommand : IRequest<Result<Updated>>
    {
        public string CurrentPassword { get; set; } = null!;

        public string NewPassword { get; set; } = null!;
    }
}

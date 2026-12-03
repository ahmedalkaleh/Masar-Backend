using Masar.Application.Features.Trips.Commands.CompleteTrip;
using Masar.Domain.Common.Results;
using MediatR;
using System;
using System.Collections.Generic;
using System.Text;

namespace Masar.Application.Features.Trips.Commands.CompleteTrip
{
    public sealed record CompleteTripCommand(Guid TripId) : IRequest<Result<Updated>>;
}

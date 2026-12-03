using Masar.Application.Features.Trips.Commands.CancelTrip;
using Masar.Domain.Common.Results;
using MediatR;
using System;
using System.Collections.Generic;
using System.Text;

namespace Masar.Application.Features.Trips.Commands.OnTheWayTrip
{
    public sealed record StartTripCommand(Guid TripId) : IRequest<Result<Updated>>;
}

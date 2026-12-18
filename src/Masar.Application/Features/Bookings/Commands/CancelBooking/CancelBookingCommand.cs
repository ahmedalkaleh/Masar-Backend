using Masar.Domain.Common.Results;
using MediatR;
using System;
using System.Collections.Generic;
using System.Text;

namespace Masar.Application.Features.Bookings.Commands.CancelBooking
{
    public record CancelBookingCommand(Guid BookingId) : IRequest<Result<Updated>>;
}

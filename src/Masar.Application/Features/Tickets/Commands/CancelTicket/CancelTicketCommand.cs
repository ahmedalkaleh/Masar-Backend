using Masar.Application.Features.Bookings.Commands.PayBooking;
using Masar.Domain.Bookings;
using Masar.Domain.Common.Results;
using Masar.Domain.Tickets;
using Masar.Domain.Trips;
using MediatR;
using Microsoft.Extensions.Configuration;
using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;

namespace Masar.Application.Features.Tickets.Commands.CancelTicket
{
    public record CancelTicketCommand(Guid TicketId)
    : IRequest<Result<Updated>>;
}

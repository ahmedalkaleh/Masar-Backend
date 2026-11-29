using Masar.Domain.Common.Results;
using MediatR;

namespace Masar.Application.Features.Bookings.Commands.PayBooking;

public sealed record PayBookingCommand(Guid BookingId) : IRequest<Result<Updated>>;
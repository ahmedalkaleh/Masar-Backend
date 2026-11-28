using Masar.Application.Features.Bookings.Dtos;
using Masar.Domain.Common.Results;
using MediatR;

namespace Masar.Application.Features.Bookings.Queries.GetBookingById;

public sealed record GetBookingByIdQuery(Guid BookingId)
    : IRequest<Result<BookingDetailsDto>>;

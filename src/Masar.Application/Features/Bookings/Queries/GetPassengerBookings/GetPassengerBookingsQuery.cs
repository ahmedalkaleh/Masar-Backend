using Masar.Application.Features.Bookings.Dtos;
using Masar.Domain.Common.Results;
using MediatR;

namespace Masar.Application.Features.Bookings.Queries.GetPassengerBookings;

public sealed record GetPassengerBookingsQuery(Guid PassengerId)
    : IRequest<Result<List<PassengerBookingSummaryDto>>>;
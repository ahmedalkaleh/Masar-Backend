using Masar.Application.Features.Bookings.Dtos;
using Masar.Application.Features.Bookings.Queries.GetPassengerBookings;
using Masar.Domain.Common.Results;
using MediatR;
using Microsoft.AspNetCore.Http;
using System;
using System.Collections.Generic;
using System.Security.Claims;
using System.Text;

namespace Masar.Application.Features.Bookings.Queries.GetAll
{
    public sealed record GetAllBookingsQuery
        : IRequest<Result<List<BookingTableDto>>>;
}

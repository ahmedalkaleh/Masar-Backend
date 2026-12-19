using Masar.Domain.Bookings;
using System;
using System.Collections.Generic;
using System.Text;

namespace Masar.Application.Features.Bookings.Dtos
{
    public class BookingTableDto
    {
        public Guid BookingId { get; init; }
        public Guid UserId { get; init; }
        public string Username { get; init; } = string.Empty;
        public Guid TripId { get; init; }
        public string BoardingStationNameAr { get; init; } = string.Empty;
        public string AlightingStationNameAr { get; init; } = string.Empty;
        public decimal TotalPrice { get; init; }
        public PaymentStatus PaymentStatus { get; init; }

    }
}

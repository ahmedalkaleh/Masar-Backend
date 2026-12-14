using System;
using System.Collections.Generic;
using System.Text;

namespace Masar.Application.Features.Trips.Dtos
{
    public class TripCarriagesWithDetailsDto
    {
        public Guid CarriageID { get; set; }

        public int CarriageNumber { get; set; }

        public int TotalSeats { get; set; }

        public int BookedSeats { get; set; }
    }
}

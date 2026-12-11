using Masar.Domain.Tickets;
using System;
using System.Collections.Generic;
using System.Text;

namespace Masar.Application.Features.Trips.Dtos
{
    public class TripCarriageSeatsDto
    {
        public Guid SeatID { get; set; }

        public string RowNumber { get; set; } = null!;

        public byte ColumnNumber { get; set; }

        public TicketStatus? Status { get; set; }
    }
}

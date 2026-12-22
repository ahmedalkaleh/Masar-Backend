using System;
using System.Collections.Generic;
using System.Text;

namespace Masar.Domain.Bookings
{
    public enum PaymentStatus
    {
        Pending,
        Paid,
        Failed,
        Expired,
        Cancelled
    }

}

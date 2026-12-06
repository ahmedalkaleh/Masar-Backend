using System;
using System.Collections.Generic;
using System.Text;

namespace Masar.Application.Features.TripStaffAssignments.Dtos
{
    public class StaffDto
    {
        public Guid StaffID { get; set; }

        public string Username {  get; set; } = string.Empty;
    }
}

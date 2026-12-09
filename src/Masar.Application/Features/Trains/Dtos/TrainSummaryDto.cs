using Masar.Domain.Trains;

namespace Masar.Application.Features.Trains.Dtos
{
    public class TrainSummaryDto
    {
        public Guid TrainID { get; set; }
        public string Code { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string TrainType { get; set; } = string.Empty;
        public string? CurrentStationNameAr { get; set; }
        public TrainStatus Status { get; set; }

    }
}

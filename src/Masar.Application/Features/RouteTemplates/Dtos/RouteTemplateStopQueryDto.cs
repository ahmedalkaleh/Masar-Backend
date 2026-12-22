namespace Masar.Application.Features.RouteTemplates.Dtos
{
    public sealed record RouteTemplateStopQueryDto
    {
        public Guid StationId { get; set; }
        public string StationName { get; set; } = string.Empty;
        public int StopOrder { get; set; }
    }
}

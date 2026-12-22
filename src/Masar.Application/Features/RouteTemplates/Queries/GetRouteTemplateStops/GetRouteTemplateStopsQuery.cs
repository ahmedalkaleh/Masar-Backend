using Masar.Application.Features.RouteTemplates.Dtos;
using Masar.Domain.Common.Results;
using MediatR;
using System;
using System.Collections.Generic;
using System.Text;

namespace Masar.Application.Features.RouteTemplates.Queries.GetRouteTemplateStops
{
    public sealed record GetRouteTemplateStopsQuery(Guid RouteTemplateId)
    : IRequest<Result<List<RouteTemplateStopQueryDto>>>;
}
